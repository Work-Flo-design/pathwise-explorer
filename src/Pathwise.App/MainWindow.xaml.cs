using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pathwise.App;

public partial class MainWindow : Window
{
    internal ExplorerPane Primary { get; }
    private ExplorerPane active = null!;
    private ExplorerPane? lower;

    public MainWindow()
    {
        InitializeComponent();
        Primary = new ExplorerPane(this, isPrimary: true);
        UpperFrame.Child = Primary;
        ActivatePane(Primary);
        PreviewKeyDown += (_, e) => active.HandleWindowKey(e);
        Closing += MainWindow_Closing;
    }

    internal bool HasRunningFileOperation => Primary.HasRunningFileOperation || lower?.HasRunningFileOperation == true;
    internal bool IsSplit => lower != null;
    internal ExplorerPane? LowerPane => lower;
    internal string? LastSplitPath { get; set; }

    internal void ActivatePane(ExplorerPane pane)
    {
        if (ReferenceEquals(active, pane) || (pane != Primary && pane != lower)) return;
        CommandHost.Content = null;
        StatusHost.Content = null;
        active = pane;
        CommandHost.Content = pane.Commands;
        StatusHost.Content = pane.Footer;
        UpdateSplitHighlight();
    }

    private void UpdateSplitHighlight()
    {
        void Highlight(Border frame, ExplorerPane? pane)
        {
            if (lower != null && pane == active)
                frame.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            else
                frame.BorderBrush = Brushes.Transparent;
        }
        Highlight(UpperFrame, Primary);
        Highlight(LowerFrame, lower);
    }

    private void Split_Click(object sender, RoutedEventArgs e) => SetSplit(lower == null);

    internal void SetSplit(bool enabled)
    {
        if (enabled == IsSplit || HasRunningFileOperation) return;
        if (enabled)
        {
            var startPath = LastSplitPath == null ? Primary.DisplayedPath
                : LastSplitPath == "@favorites" ? null : LastSplitPath;
            lower = new ExplorerPane(this, startPath: startPath);
            lower.CopySessionVisibility(Primary);
            UpperRow.MinHeight = LowerRow.MinHeight = 130;
            UpperRow.Height = LowerRow.Height = new GridLength(1, GridUnitType.Star);
            DividerRow.Height = new GridLength(8);
            LowerFrame.Child = lower;
            ActivatePane(lower);
            lower.FocusFiles();
        }
        else
        {
            RememberSplitPath();
            var removed = lower!;
            ActivatePane(Primary);
            lower = null;
            LowerFrame.Child = null;
            removed.StopExplorer();
            UpperRow.MinHeight = LowerRow.MinHeight = 0;
            UpperRow.Height = new GridLength(1, GridUnitType.Star);
            LowerRow.Height = DividerRow.Height = new GridLength(0);
            UpdateSplitHighlight();
            Primary.FocusFiles();
            Primary.SaveSettings();
        }
        SplitDivider.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        SplitButton.Content = enabled ? "Teilung schliessen" : "Fenster teilen";
        ActionIcon.SetGlyph(SplitButton, enabled ? ActionIcon.Close : ActionIcon.Split);
        SplitButton.ToolTip = enabled ? "Untere Hälfte schliessen" : "Eine zweite Hälfte mit drei Bereichen öffnen";
    }

    private void RememberSplitPath()
    {
        if (lower is { HasNavigated: true }) LastSplitPath = lower.DisplayedPath ?? "@favorites";
    }

    internal void AcceptSharedSettings(SavedSettings saved)
    {
        LastSplitPath = saved.LastSplitPath;
        Primary.AcceptSharedSettings(saved);
        lower?.AcceptSharedSettings(saved);
    }

    internal Task ShareVisibilityAsync(ExplorerPane source) =>
        (source == Primary ? lower : Primary)?.CopySessionVisibilityAsync(source) ?? Task.CompletedTask;

    internal Task RefreshSiblingAsync(ExplorerPane source, HashSet<string> parents) =>
        (source == Primary ? lower : Primary)?.RefreshAffectedLocationsAsync(parents) ?? Task.CompletedTask;

    private void NewWindow_Click(object sender, RoutedEventArgs e) => active.OpenNewWindow();
    private void Settings_Click(object sender, RoutedEventArgs e) => OpenSettingsFromBackground();
    internal void OpenSettingsFromBackground() => active.OpenSettingsFromBackground();
    internal Task SetIndexPauseFromBackgroundAsync(bool paused) => active.SetIndexPauseFromBackgroundAsync(paused);

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (HasRunningFileOperation)
        {
            e.Cancel = true;
            active.ReportBusy();
            return;
        }
        RememberSplitPath();
        lower?.StopExplorer();
        Primary.StopExplorer();
        Primary.SaveSettings();
    }
}
