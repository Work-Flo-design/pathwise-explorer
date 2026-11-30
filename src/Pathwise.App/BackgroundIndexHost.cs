using System.IO;
using System.Reflection;
using Pathwise.Core;

namespace Pathwise.App;

// Owns the single index for the entire process; windows borrow it and never dispose it.
internal sealed class BackgroundIndexHost : IDisposable
{
    private readonly object gate = new();
    private readonly string cachePath;
    private SearchIndex? index;
    private SearchRoot[] sources = [];
    private bool disposed;
    private int limitMb;
    internal bool Paused { get; private set; }
    internal string? DiscoveryError { get; private set; }
    internal BackgroundIndexHost(string profile, SavedSettings settings)
    {
        cachePath = Path.Combine(profile, "SearchIndex");
        limitMb = settings.IndexLimitMb >= 16 ? settings.IndexLimitMb : 1024;
        Paused = settings.IndexPaused;
    }
    internal SearchIndex GetIndex()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (index == null)
            {
                var testFolder = typeof(BackgroundIndexHost).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                    .FirstOrDefault(attribute => attribute.Key == "PathwiseDevelopmentIndexRoot")?.Value;
                index = new(cachePath, limitMb * 1024L * 1024, excludedDirectory: testFolder);
                index.Configure(limitMb * 1024L * 1024, Paused);
            }
            return index;
        }
    }
    internal Task DiscoverAsync(Func<Task<IEnumerable<SearchRoot>>>? discover = null) => Task.Run(async () =>
    {
        try
        {
            // Registering sources can open SQLite and read a saved scan checkpoint.
            var discovered = await (discover ?? IndexSources.DiscoverAsync)();
            AddSources(discovered);
            DiscoveryError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        { DiscoveryError = "Einige Speicherorte konnten noch nicht ermittelt werden; erneuter Versuch folgt."; }
    });
    internal void AddSources(IEnumerable<SearchRoot> additions)
    {
        lock (gate)
        {
            if (disposed) return;
            sources = sources.Concat(additions).DistinctBy(r => r.Path, StringComparer.OrdinalIgnoreCase).ToArray();
            GetIndex().Start(sources, Paused);
        }
    }
    internal void Configure(int megabytes, bool paused)
    {
        lock (gate)
        {
            limitMb = megabytes >= 16 ? megabytes : 1024; Paused = paused;
            GetIndex().Configure(limitMb * 1024L * 1024, paused);
        }
    }
    internal void Reset(bool rebuild)
    {
        lock (gate)
        {
            Paused = true;
            GetIndex().Configure(limitMb * 1024L * 1024, true);
            GetIndex().Clear();
            index!.Dispose();
            index = null;
            Paused = !rebuild;
            GetIndex().Start(sources, Paused);
        }
    }
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true; index?.Dispose(); index = null;
        }
    }
}
