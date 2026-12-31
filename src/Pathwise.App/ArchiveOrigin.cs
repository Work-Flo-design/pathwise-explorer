using System.IO;

namespace Pathwise.App;

internal static class ArchiveOrigin
{
    private const string StreamName = ":Zone.Identifier";
    private const int MaximumLength = 64 * 1024;

    internal static byte[]? Read(string path)
    {
        try
        {
            using var stream = new FileStream(path + StreamName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length is <= 0 or > MaximumLength)
                throw new IOException("Die Internetmarkierung des Archivs ist ungültig.");
            var bytes = new byte[(int)stream.Length];
            stream.ReadExactly(bytes);
            return bytes;
        }
        catch (FileNotFoundException) { return null; }
        catch (IOException error) when ((error.HResult & 0xffff) is 1 or 50 or 123) { return null; }
    }

    internal static void Write(string path, byte[]? zone)
    {
        if (zone == null) return;
        try { File.WriteAllBytes(path + StreamName, zone); }
        catch (IOException error)
        {
            throw new IOException("Die Internetmarkierung kann am gewählten Ziel nicht gespeichert werden.", error);
        }
    }
}
