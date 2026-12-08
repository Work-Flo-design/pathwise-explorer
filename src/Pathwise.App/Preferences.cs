using System.IO;
using System.Text.Json;
using Pathwise.Core;

namespace Pathwise.App;

public enum ContentView { ExtraLarge, Large, Medium, Small, Details }
internal sealed record FolderPreferences(ContentView? View = null, SortField? Sort = null, bool? Descending = null);
internal sealed record SavedSettings(
    double Width = 1360, double Height = 840, double LeftPane = 1, double MiddlePane = 1,
    string Theme = "System übernehmen", bool Maximized = false,
    SortField Sort = SortField.Name, bool Descending = false, string[]? SourceOrder = null,
    double RightPane = 2, ContentView View = ContentView.Details,
    Dictionary<string, FolderPreferences>? Folders = null, int Schema = 6, double TooltipOpacity = 0.75, int TooltipDelayMilliseconds = 500, int IndexLimitMb = 1024, bool IndexPaused = false, bool BackgroundIndex = true, bool AutoStart = false,
    string? LastSplitPath = null, bool AutoUpdate = false, bool RestartForUpdate = false,
    UpdateMode? AutomaticUpdateMode = null, string? SkippedUpdateVersion = null)
{
    internal UpdateMode EffectiveUpdateMode => AutomaticUpdateMode is { } mode && Enum.IsDefined(mode)
        ? mode : AutoUpdate ? RestartForUpdate ? UpdateMode.Prompt : UpdateMode.OnClose : UpdateMode.Off;
}

internal static class SettingsStore
{
    internal static SavedSettings Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return new();
            // Detect legacy pane sizes, which did not store the right pane separately.
            var text = File.ReadAllText(path);
            var settings = JsonSerializer.Deserialize<SavedSettings>(text) ?? new();
            using var json = JsonDocument.Parse(text);
            if (!json.RootElement.TryGetProperty("RightPane", out _) && json.RootElement.TryGetProperty("LeftPane", out _) && json.RootElement.TryGetProperty("MiddlePane", out _))
                settings = settings with { RightPane = Math.Max(320, settings.Width - 52 - settings.LeftPane - settings.MiddlePane) };
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    internal static SavedSettings MergeWindow(SavedSettings current, SavedSettings baseline, SavedSettings latest)
    {
        var folders = new Dictionary<string, FolderPreferences>(latest.Folders ?? [], StringComparer.OrdinalIgnoreCase);
        var before = baseline.Folders ?? [];
        var now = current.Folders ?? [];
        foreach (string key in before.Keys)
            if (!now.ContainsKey(key)) folders.Remove(key);
        foreach (var pair in now)
            if (!before.TryGetValue(pair.Key, out var previous) || previous != pair.Value) folders[pair.Key] = pair.Value;
        return current with
        {
            Theme = current.Theme == baseline.Theme ? latest.Theme : current.Theme,
            Sort = current.Sort == baseline.Sort ? latest.Sort : current.Sort,
            Descending = current.Descending == baseline.Descending ? latest.Descending : current.Descending,
            View = current.View == baseline.View ? latest.View : current.View,
            TooltipOpacity = current.TooltipOpacity == baseline.TooltipOpacity ? latest.TooltipOpacity : current.TooltipOpacity,
            TooltipDelayMilliseconds = current.TooltipDelayMilliseconds == baseline.TooltipDelayMilliseconds ? latest.TooltipDelayMilliseconds : current.TooltipDelayMilliseconds,
            IndexLimitMb = current.IndexLimitMb == baseline.IndexLimitMb ? latest.IndexLimitMb : current.IndexLimitMb,
            IndexPaused = current.IndexPaused == baseline.IndexPaused ? latest.IndexPaused : current.IndexPaused,
            BackgroundIndex = current.BackgroundIndex == baseline.BackgroundIndex ? latest.BackgroundIndex : current.BackgroundIndex,
            AutoStart = current.AutoStart == baseline.AutoStart ? latest.AutoStart : current.AutoStart,
            AutoUpdate = false,
            RestartForUpdate = false,
            AutomaticUpdateMode = current.EffectiveUpdateMode == baseline.EffectiveUpdateMode
                ? latest.EffectiveUpdateMode : current.EffectiveUpdateMode,
            SkippedUpdateVersion = latest.SkippedUpdateVersion,
            LastSplitPath = current.LastSplitPath == baseline.LastSplitPath ? latest.LastSplitPath : current.LastSplitPath,
            SourceOrder = (current.SourceOrder ?? []).SequenceEqual(baseline.SourceOrder ?? [], StringComparer.OrdinalIgnoreCase) ? latest.SourceOrder : current.SourceOrder,
            Folders = folders
        };
    }

    internal static void Write(string path, SavedSettings value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value));
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
