using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunDisplaySettingsChecksAsync(string fixture, Action<bool, string> check)
    {
        var saved = CaptureSettings();
        string file = Path.Combine(fixture, "display-settings.json");
        try
        {
            check(new SavedSettings().TooltipDelayMilliseconds == 500 && tooltipDelayMilliseconds == 500,
                "New installations use a shared 500 ms hover delay");
            check(new SavedSettings().TooltipOpacity == .75, "New installations default to 75 percent tooltip opacity");
            var expectedInterval = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("--check-update-minutes=", StringComparison.Ordinal));
            if (expectedInterval != null)
                check(UpdateCoordinator.AutomaticCheckInterval == TimeSpan.FromMinutes(int.Parse(expectedInterval["--check-update-minutes=".Length..])),
                    "The built update interval matches the requested package configuration");
            check(PortableUpdate.RestartArgument(false, true) == "background",
                "An update on close restarts the enabled background process without a window");
            check(PortableUpdate.RestartArgument(false, false) == "stop",
                "An update on close leaves PathWise stopped when background operation is disabled");
            check(PortableUpdate.RestartArgument(true, false) == "window" && PortableUpdate.RestartArgument(true, true) == "window",
                "An immediate update reopens the Explorer window");
            check(!PortableUpdate.NeedsElevation(fixture) && !Directory.EnumerateFiles(fixture, ".pathwise-update-*").Any(),
                "A writable update directory needs no UAC and leaves no write-probe file");
            check(PortableUpdate.HasLocalVolumeMapping(Path.GetPathRoot(Environment.SystemDirectory)!)
                && !PortableUpdate.HasLocalVolumeMapping(@"\\example\share\"),
                "The local system volume is accepted while a UNC path has no local volume mapping");
            File.WriteAllText(file, """{"Width":1360,"Height":840,"Theme":"Dunkel"}""");
            check(SettingsStore.Read(file).TooltipOpacity == .75, "Old settings without opacity migrate to 75 percent");
            check(SettingsStore.Read(file).TooltipDelayMilliseconds == 500, "Old settings adopt the 500 ms hover delay");
            ApplySavedSettings(new(Theme: "Dunkel", TooltipOpacity: .95));
            ApplyTheme();
            var brush = (SolidColorBrush)Application.Current.Resources["InformationBackgroundBrush"];
            check(brush.Color.A == 255 && brush.Opacity == .95 && brush.IsFrozen,
                "Tooltip opacity is absolute rather than multiplied by the translucent theme surface");
            var tip = new EntryInfoTip(new("sample.txt", Path.Combine(fixture, "sample.txt"), false, 1, null));
            check(tip.Opacity == 1 && ReferenceEquals(tip.Background, brush)
                && ReferenceEquals(tip.Foreground, Application.Current.Resources["TextBrush"]),
                "Only the tooltip background receives the chosen opacity; text keeps the theme brush");
            var plain = new ToolTip();
            PointerToolTips.Attach(plain);
            check(ReferenceEquals(plain.Background, brush) && plain.Opacity == 1,
                "Ordinary and manual tooltips use the same background opacity");

            ApplySavedSettings(new(Theme: "System übernehmen", TooltipOpacity: .75));
            ApplyTheme();
#pragma warning disable WPF0001
            check(Host.ThemeMode == System.Windows.ThemeMode.System && Application.Current.ThemeMode == System.Windows.ThemeMode.System,
                "System profile continues to delegate appearance to Windows");
#pragma warning restore WPF0001
            check(((SolidColorBrush)Application.Current.Resources["InformationBackgroundBrush"]).Opacity == .75,
                "System profile allows the independent tooltip opacity override");
            var dialog = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false, tooltipOpacity) { Owner = Host };
            try
            {
                dialog.Show();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(dialog.SettingsTabs.Items.OfType<TabItem>().Select(t => (string)t.Header)
                    .SequenceEqual(new[] { "Allgemein", "Darstellung", "Suchindex", "Update" }), "Settings offer General, Appearance, Search Index and Update");
                dialog.SettingsTabs.SelectedIndex = 3;
                dialog.SetUpdateAction(UpdatePhase.Ready, requiresElevation: true);
                check(dialog.UpdateShield.Visibility == Visibility.Visible && dialog.UpdateShield.Source != null
                    && dialog.UpdateActionGlyph.Visibility == Visibility.Collapsed
                    && dialog.UpdateActionLabel.Text == "Jetzt aktualisieren", "A protected install shows the Windows shield on the update button");
                dialog.SetUpdateAction(UpdatePhase.Found, requiresElevation: true);
                check(dialog.UpdateShield.Visibility == Visibility.Collapsed && dialog.UpdateActionLabel.Text == "Jetzt herunterladen"
                    && dialog.UpdateActionGlyph.Visibility == Visibility.Visible && dialog.UpdateActionGlyph.Text == ActionIcon.Download,
                    "Downloading shows the download icon");
                dialog.SetUpdateAction(UpdatePhase.Ready, requiresElevation: false);
                check(dialog.UpdateShield.Visibility == Visibility.Collapsed, "A writable installation needs no shield");
                dialog.ConfigureUpdateUi(null, UpdateMode.OnClose);
                check(dialog.AutoUpdateMode.Items.OfType<ComboBoxItem>().Select(item => (string)item.Content).SequenceEqual(
                    new[] { "Updates nur manuell suchen und installieren", "Updates beim Schliessen automatisch installieren", "Bei verfügbaren Updates benachrichtigen" })
                    && dialog.UpdateModeChoice == UpdateMode.OnClose, "Update mode offers the three requested options");
                dialog.AutoUpdateMode.SelectedIndex = 2;
                check(dialog.UpdateModeChoice == UpdateMode.Prompt, "The third option asks before installing");

                var legacy = new SavedSettings(AutoUpdate: true, RestartForUpdate: true);
                check(new SavedSettings().EffectiveUpdateMode == UpdateMode.Off && legacy.EffectiveUpdateMode == UpdateMode.Prompt
                    && (legacy with { RestartForUpdate = false }).EffectiveUpdateMode == UpdateMode.OnClose,
                    "Update settings preserve disabled and on-close modes and require consent for older automatic restart settings");
                const string skipped = "0.7.16";
                var before = new SavedSettings();
                var merged = SettingsStore.MergeWindow(before with { AutomaticUpdateMode = dialog.UpdateModeChoice }, before,
                    before with { SkippedUpdateVersion = skipped });
                SettingsStore.Write(file, merged);
                var reopened = SettingsStore.Read(file);
                check(reopened.EffectiveUpdateMode == UpdateMode.Prompt && reopened.SkippedUpdateVersion == skipped,
                    "Saving and reopening settings retains both the update mode and the skipped version");

                foreach (var (label, expected) in new[]
                {
                    ("Ja", UpdateChoice.Install), ("Nein", UpdateChoice.Skip), ("Später", UpdateChoice.Later)
                })
                {
                    var popup = new UpdatePrompt(Version.Parse(skipped), dialog, requiresElevation: true);
                    popup.Show();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    if (label == "Ja")
                        check(popup.YesShield.IsVisible && popup.YesShield.Source != null,
                            "The automatic prompt shows the Windows shield on Yes when elevation is required");
                    var button = label == "Ja" ? popup.YesButton : VisualChildren<Button>(popup).Single(item => Equals(item.Content, label));
                    button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    check(popup.Choice == expected && !popup.IsVisible, $"Update prompt maps {label} to {expected}");
                }
                var ordinaryPrompt = new UpdatePrompt(Version.Parse(skipped), dialog, requiresElevation: false);
                check(ordinaryPrompt.YesShield.Visibility == Visibility.Collapsed && ordinaryPrompt.YesShield.Source == null,
                    "The automatic prompt has no shield for a writable installation");
                ordinaryPrompt.Close();
                dialog.SettingsTabs.SelectedIndex = 1;
                dialog.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(dialog.TooltipOpacityChoice == .75 && dialog.DefaultTheme.Items.Count == 4,
                    "Appearance exposes 75 percent and the existing four profiles");
                check(dialog.TooltipDelayChoice == 500, "Appearance shows the current 500 ms hover delay");
                dialog.TooltipDelaySlider.Value = 1250;
                check(dialog.TooltipDelayChoice == 1250, "Appearance allows a custom hover delay");
                VisualChildren<Button>(dialog).Single(b => (b.Content as string) == "Auf 500 ms zurücksetzen")
                    .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                check(dialog.TooltipDelayChoice == 500, "Delay reset restores 500 ms");
                var left = VisualChildren<TreeViewItem>(Locations).First(t => t.ToolTip != null);
                check(ToolTipService.GetInitialShowDelay(left) == 500 && ToolTipService.GetBetweenShowDelay(left) == 0,
                    "Loaded navigation items wait 500 ms without accelerated follow-up tooltips");
                dialog.TooltipDelaySlider.ToolTip = "Delay control";
                SetTooltipDelay(1250);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(ToolTipService.GetInitialShowDelay(left) == 1250
                    && ToolTipService.GetInitialShowDelay(dialog.TooltipDelaySlider) == 1250,
                    "Existing targets update their delay immediately without reopening the window");
                var fresh = new ListViewItem { ToolTip = "New row" };
                var host = (StackPanel)((Grid)dialog.TooltipDelaySlider.Parent).Parent;
                host.Children.Add(fresh);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(ToolTipService.GetInitialShowDelay(fresh) == 1250 && ToolTipService.GetBetweenShowDelay(fresh) == 0,
                    "New and virtualized rows receive the chosen delay before hovering");
                var text = new System.Windows.Documents.Run("Text");
                ToolTipService.SetToolTip(text, "Text tooltip");
                var textHost = new TextBlock();
                textHost.Inlines.Add(text);
                host.Children.Add(textHost);
                check(ToolTipService.GetInitialShowDelay(text) == 1250 && ToolTipService.GetBetweenShowDelay(text) == 0,
                    "Text tooltip targets use the same delay policy");
                hoverItem = fresh;
                hoverCancellation = new CancellationTokenSource();
                var cancelled = ShowFolderCountAsync(fresh, new("fixture", fixture, true, null, null), hoverCancellation);
                await Task.Delay(70);
                check(folderTip == null && !cancelled.IsCompleted, "Middle hover waits for the selected delay before showing or counting");
                SetTooltipDelay(500);
                await cancelled;
                check(hoverItem == null && folderTip == null, "Changing the delay cancels a pending middle tooltip");
                host.Children.Remove(fresh);
                host.Children.Remove(textHost);
                check(dialog.TooltipDelaySlider.Maximum == 3000, "Hover delay is limited to 3000 ms");
                dialog.TooltipDelayInput.Text = "137";
                check(dialog.TooltipDelayChoice == 137 && dialog.ApplyButton.IsEnabled,
                    "Keyboard input accepts exact millisecond values without rounding to slider ticks");
                dialog.TooltipDelayInput.Text = "3000";
                check(dialog.TooltipDelayChoice == 3000, "Keyboard input accepts the maximum delay");
                dialog.TooltipDelayInput.Text = "3001";
                check(!dialog.ApplyButton.IsEnabled && dialog.TooltipInputError.Visibility == Visibility.Visible,
                    "Delay beyond 3000 ms is rejected with a visible explanation");
                dialog.TooltipDelayInput.Text = "";
                check(!dialog.ApplyButton.IsEnabled, "An empty numeric field cannot be applied");
                dialog.TooltipDelayInput.Text = "invalid";
                check(!dialog.ApplyButton.IsEnabled && dialog.TooltipDelayChoice == 3000,
                    "Invalid pasted text preserves the last valid delay and prevents confirmation");
                dialog.TooltipDelayInput.Text = "500";
                dialog.TooltipOpacityInput.Text = "63";
                check(Math.Abs(dialog.TooltipOpacityChoice - .63) < .0001 && dialog.ApplyButton.IsEnabled,
                    "Keyboard percentage input updates the background opacity");
                dialog.TooltipOpacityInput.Text = "101";
                check(!dialog.ApplyButton.IsEnabled, "Opacity above 100 percent cannot be applied");
                dialog.TooltipOpacityInput.Text = "-1";
                check(!dialog.ApplyButton.IsEnabled, "Negative opacity cannot be applied");
                dialog.TooltipOpacityInput.Text = "0";
                check(dialog.TooltipOpacityChoice == 0 && dialog.ApplyButton.IsEnabled, "Zero percent opacity is accepted");
                dialog.TooltipOpacityInput.Text = "100";
                check(dialog.TooltipOpacityChoice == 1, "Full opacity is accepted");
                dialog.TooltipOpacityInput.Text = "75";
                dialog.TooltipDelayInput.Text = "0";
                check(dialog.TooltipDelayChoice == 0, "Zero millisecond delay is accepted");
                VisualChildren<Button>(dialog).Single(b => (b.Content as string) == "Auf 500 ms zurücksetzen")
                    .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                check(dialog.TooltipDelayInput.Text == "500" && dialog.TooltipOpacityInput.Text == "75",
                    "Reset updates the editable numeric fields");
                dialog.TooltipOpacitySlider.Value = .42;
                check(Math.Abs(dialog.TooltipOpacityChoice - .42) < .0001, "Opacity slider accepts a custom percentage");
                var reset = VisualChildren<Button>(dialog).Single(b => (b.Content as string) == "Auf 75 % zurücksetzen");
                reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                check(dialog.TooltipOpacityChoice == .75, "Reset button restores 75 percent");

                // Render our own settings client area as a local QA artifact.
                var content = (FrameworkElement)dialog.Content;
                var size = content.RenderSize;
                var drawing = new DrawingVisual();
                using (var dc = drawing.RenderOpen())
                {
                    dc.DrawRectangle((Brush)Application.Current.Resources["CanvasBrush"], null, new Rect(size));
                    dc.DrawRectangle(new VisualBrush(content), null, new Rect(size));
                }
                var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height), 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(drawing);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var output = File.Create(Path.Combine(AppContext.BaseDirectory, "settings-darstellung-check.png"));
                encoder.Save(output);
                check(size.Width > 300 && size.Height > 200 && dialog.ActualHeight <= dialog.MaxHeight + 1,
                    "Appearance tab renders within the available settings window");
            }
            finally { dialog.Close(); }
            check(tooltipOpacity == .75, "Changing the dialog does not modify applied settings before confirmation");

            check(tooltipDelayMilliseconds == 500, "Unconfirmed dialog changes leave the applied delay unchanged");
            tooltipOpacity = .92;
            SetTooltipDelay(800);
            SettingsStore.Write(file, CaptureSettings());
            ApplySavedSettings(SettingsStore.Read(file));
            check(tooltipDelayMilliseconds == 800, "Custom delay survives a settings-file round trip");
            ApplySavedSettings(CaptureSettings() with { TooltipDelayMilliseconds = -1 });
            check(tooltipDelayMilliseconds == 500, "Invalid stored delay falls back to 500 ms");
            check(tooltipOpacity == .92, "Custom tooltip opacity survives settings-file round trip");
            ApplySavedSettings(CaptureSettings() with { TooltipDelayMilliseconds = 4500 });
            check(tooltipDelayMilliseconds == 3000, "Previously saved delays above three seconds migrate to 3000 ms");
            ApplySavedSettings(new(TooltipOpacity: double.NaN));
            check(tooltipOpacity == .75, "Invalid stored opacity falls back to 75 percent");
            check(InformationBackground(Brushes.White, 0).Opacity == 0
                && InformationBackground(Brushes.Black, 1).Opacity == 1,
                "Transparent and fully opaque endpoints are supported");
        }
        finally { ApplySavedSettings(saved); ApplyFolderPreferences(); }
    }
}
