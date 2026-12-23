using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace Pathwise.Core;

public sealed record ProgramRelease(Version Version, Uri Download, long Size, string Sha256, Uri Signature);

public sealed class ProgramUpdates(HttpClient http)
{
    private const string Repository = "Work-Flo-design/pathwise-explorer";
    private const string ReleaseFeed = "https://api.github.com/repos/" + Repository + "/releases?per_page=30";
    private const long MaximumSize = 64 * 1024 * 1024;
    internal const int SignatureSize = 64;
    private const string SigningPublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEBkTEwuW10wxnybsF1QUPsCOs0QRoXPov2yCLkq3S3TiSBrnlrx4ioFbOEUaUZTsktxRJgHk3sDJnHzDE0KYIrg==";
    public const string Executable = "PathwiseExplorer.exe";
    public static IReadOnlyList<string> ProgramFiles { get; } = Array.AsReadOnly(new[]
    {
        "PathwiseExplorer.dll", "Pathwise.Core.dll", "PathwiseExplorer.deps.json",
        "PathwiseExplorer.runtimeconfig.json", Executable
    });

    public async Task<ProgramRelease?> FindAsync(Version installed, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleaseFeed);
        request.Headers.UserAgent.ParseAdd("PathwiseExplorer/" + installed.ToString(3));
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new IOException("Die GitHub-Releases sind öffentlich nicht erreichbar.");
        response.EnsureSuccessStatusCode();
        await using var content = await response.Content.ReadAsStreamAsync(token);
        using var json = await JsonDocument.ParseAsync(content, cancellationToken: token);
        ProgramRelease? newest = null;
        bool newerRelease = false;
        foreach (var release in json.RootElement.EnumerateArray())
        {
            string? tag = release.GetProperty("tag_name").GetString();
            if (tag == null || !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version)
                || version.Build < 0 || version.Revision >= 0 || tag != "v" + version.ToString(3)
                || version <= installed || newest?.Version >= version || release.GetProperty("draft").GetBoolean()) continue;
            newerRelease = true;
            if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
                throw new IOException("Für diese Prozessorarchitektur ist kein automatisches Update verfügbar.");
            string name = $"Pathwise-Explorer-{version.ToString(3)}.zip";
            var assets = release.GetProperty("assets");
            foreach (var asset in assets.EnumerateArray())
            {
                if (!string.Equals(asset.GetProperty("name").GetString(), name, StringComparison.OrdinalIgnoreCase)) continue;
                string? digest = asset.TryGetProperty("digest", out var value) ? value.GetString() : null;
                long size = asset.GetProperty("size").GetInt64();
                string path = $"/{Repository}/releases/download/{tag}/{asset.GetProperty("name").GetString()}";
                if (digest is not { Length: 71 } || !digest.StartsWith("sha256:", StringComparison.Ordinal)
                    || !digest[7..].All(Uri.IsHexDigit) || size <= 0 || size > MaximumSize
                    || !Uri.TryCreate(asset.GetProperty("browser_download_url").GetString(), UriKind.Absolute, out var url)
                    || !string.Equals(url.AbsoluteUri, "https://github.com" + path, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Das GitHub-Paket hat keine gültige Downloadadresse, Grösse oder Prüfsumme.");
                string signatureName = name + ".sig";
                var signature = assets.EnumerateArray().FirstOrDefault(candidate =>
                    string.Equals(candidate.GetProperty("name").GetString(), signatureName, StringComparison.Ordinal));
                string signatureUrl = $"https://github.com/{Repository}/releases/download/{tag}/{signatureName}";
                if (signature.ValueKind == JsonValueKind.Undefined || signature.GetProperty("size").GetInt64() != SignatureSize
                    || !string.Equals(signature.GetProperty("browser_download_url").GetString(), signatureUrl, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Für das GitHub-Update fehlt die gültige PathWise-Signatur.");
                newest = new(version, url, size, digest[7..], new Uri(signatureUrl));
                break;
            }
        }
        if (newest == null && newerRelease) throw new IOException("Für die neuere Version fehlt ein passendes Programm-ZIP.");
        return newest;
    }

    public async Task DownloadAsync(ProgramRelease release, string archive, string destination, CancellationToken token)
    {
        using var response = await http.GetAsync(release.Download, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var input = await response.Content.ReadAsStreamAsync(token);
        await using (var output = new FileStream(archive, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            byte[] buffer = new byte[81920];
            long received = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, token)) > 0)
            {
                received += read;
                if (received > release.Size) throw new IOException("Das Downloadpaket ist grösser als angekündigt.");
                hash.AppendData(buffer, 0, read);
                await output.WriteAsync(buffer.AsMemory(0, read), token);
            }
            if (received != release.Size || !Convert.ToHexString(hash.GetHashAndReset()).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Die Grösse oder SHA-256-Prüfsumme des Downloads stimmt nicht.");
        }

        using var signatureResponse = await http.GetAsync(release.Signature, HttpCompletionOption.ResponseHeadersRead, token);
        signatureResponse.EnsureSuccessStatusCode();
        await using var signatureStream = await signatureResponse.Content.ReadAsStreamAsync(token);
        byte[] signature = new byte[SignatureSize];
        await signatureStream.ReadExactlyAsync(signature, token);
        if (await signatureStream.ReadAsync(new byte[1], token) != 0)
            throw new IOException("Die Signaturdatei hat eine ungültige Grösse.");
        await File.WriteAllBytesAsync(archive + ".sig", signature, token);
        await ExtractVerifiedAsync(archive, destination, release.Version, token);
    }

    public static async Task ExtractVerifiedAsync(string archive, string destination, Version expected, CancellationToken token)
    {
        await using var signatureStream = File.OpenRead(archive + ".sig");
        if (signatureStream.Length != SignatureSize)
            throw new InvalidDataException("Die Signaturdatei hat eine ungültige Grösse.");
        byte[] signature = new byte[SignatureSize];
        await signatureStream.ReadExactlyAsync(signature, token);
        await using var package = File.OpenRead(archive);
        long size = package.Length;
        if (size <= 0 || size > MaximumSize)
            throw new InvalidDataException("Das Updatepaket hat eine ungültige Grösse.");
        byte[] packageBytes = new byte[(int)size];
        await package.ReadExactlyAsync(packageBytes, token);
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(SigningPublicKey), out _);
        if (!key.VerifyData(packageBytes, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
            throw new InvalidDataException("Die digitale PathWise-Signatur des Updatepakets ist ungültig.");
        token.ThrowIfCancellationRequested();
        // The installer only extracts the verified snapshot, even if the cache changes.
        using var verified = new MemoryStream(packageBytes, writable: false);
        using var zip = new ZipArchive(verified, ZipArchiveMode.Read);
        var pending = new HashSet<string>(ProgramFiles, StringComparer.OrdinalIgnoreCase);
        long total = 0;
        Directory.CreateDirectory(destination);
        foreach (var entry in zip.Entries)
        {
            token.ThrowIfCancellationRequested();
            bool license = entry.FullName.Equals("LICENSE", StringComparison.OrdinalIgnoreCase);
            bool notices = entry.FullName.Equals("THIRD_PARTY_NOTICES.md", StringComparison.OrdinalIgnoreCase);
            if (!license && !notices && !ProgramFiles.Contains(entry.FullName, StringComparer.OrdinalIgnoreCase)) continue;
            if ((!license && !notices && !pending.Remove(entry.FullName)) || entry.Length <= 0 || entry.Length > MaximumSize - total)
                throw new InvalidDataException("Das ZIP enthält ungültige Programmdateien.");
            total += entry.Length;
            entry.ExtractToFile(Path.Combine(destination, entry.FullName));
        }
        if (pending.Count != 0 || FileVersionInfo.GetVersionInfo(Path.Combine(destination, "PathwiseExplorer.dll")).FileVersion
            is not string actual || !Version.TryParse(actual, out var version) || version.ToString(3) != expected.ToString(3))
            throw new InvalidDataException("Die Programmdateien im ZIP sind unvollständig oder haben eine andere Version.");
    }
}
