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
    Dictionary<string, FolderPreferences>? Folders = null, int Schema = 6, double TooltipOpacity = 0.75, int TooltipDelayMilliseconds = 500, int IndexLimitMb = 1024, bool IndexPaused = false, bool BackgroundIndex = true, bool AutoStart = false);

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
