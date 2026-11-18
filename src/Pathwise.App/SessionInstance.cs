using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;

namespace Pathwise.App;

// One owner for the private user index. The pipe accepts only a fixed activation byte.
internal sealed class SessionInstance : IDisposable
{
    private readonly FileStream lease;
    private readonly CancellationTokenSource lifetime = new();
    private readonly string pipeName;
    private Task? listener;
    private SessionInstance(FileStream lease, string pipeName) { this.lease = lease; this.pipeName = pipeName; }
    private static string Name(string profile) => "PathwiseExplorer-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(profile).ToUpperInvariant())))[..32];
    internal static SessionInstance? TryOwn(string profile)
    {
        Directory.CreateDirectory(profile);
        try { return new(new FileStream(Path.Combine(profile, "session.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None), Name(profile)); }
        catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33) { return null; }
    }
    internal void Listen(Action activate)
    {
        listener = Task.Run(async () =>
        {
            while (!lifetime.IsCancellationRequested)
            {
                try
                {
                    using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, 16, 16);
                    await pipe.WaitForConnectionAsync(lifetime.Token);
                    using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                    request.CancelAfter(TimeSpan.FromSeconds(3));
                    byte[] command = new byte[1];
                    if (await pipe.ReadAsync(command, request.Token) == 1 && command[0] == 1)
                    {
                        activate();
                        await pipe.WriteAsync(new byte[] { 1 }, request.Token);
                    }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { if (!lifetime.IsCancellationRequested) await Task.Delay(250); }
            }
        });
    }
    internal static async Task<bool> ActivateAsync(string profile)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var pipe = new NamedPipeClientStream(".", Name(profile), PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.ConnectAsync(timeout.Token);
            await pipe.WriteAsync(new byte[] { 1 }, timeout.Token);
            byte[] response = new byte[1];
            return await pipe.ReadAsync(response, timeout.Token) == 1 && response[0] == 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException) { return false; }
    }
    public void Dispose()
    {
        lifetime.Cancel();
        // The listener never touches index files. Closing the lease releases ownership even after a crash.
        lease.Dispose();
    }
}
