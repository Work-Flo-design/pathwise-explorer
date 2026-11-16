using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Pathwise.App;

public partial class MainWindow
{
    private async Task RunFilterTipChecksAsync(string fixture, Action<bool, string> check)
    {
        string root = Path.Combine(fixture, "FilterTips");
        string empty = Path.Combine(root, "Empty"), branch = Path.Combine(root, "Keep");
        Directory.CreateDirectory(Path.Combine(empty, "nested", "deeper"));
        Directory.CreateDirectory(Path.Combine(branch, "one", "two"));
        File.WriteAllText(Path.Combine(branch, "one", "two", "file.txt"), "");
        File.WriteAllText(Path.Combine(root, "root.txt"), "synthetic");
        try
        {
            await NavigateAsync(root);
            check(MiddleFileFilter.IsChecked != true && RightFileFilter.IsChecked != true, "Both folder filters start disabled");
            RightFileFilter.IsChecked = true;
            await RightFilterTask;
            check(Contents.Items.OfType<Pathwise.Core.BrowserEntry>().Select(e => e.Name).Order()
                .SequenceEqual(new[] { "Keep", "root.txt" }.Order()), "Right filter removes a fileless subtree while retaining files and deep nonempty branches");
            check(Folders.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "Empty"), "Right filter does not filter the middle pane");
            MiddleFileFilter.IsChecked = true;
            await MiddleFilterTask;
            check(Folders.Items.OfType<Pathwise.Core.BrowserEntry>().Select(e => e.Name).Order()
                .SequenceEqual(new[] { "..", "Keep" }.Order()), "Middle filter retains parent navigation and the deep file path");
            RightFileFilter.IsChecked = false;
            check(Contents.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "Empty")
                && !Folders.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "Empty"),
                "Filters can be switched independently without losing original entries");
            MiddleFileFilter.IsChecked = false;
            var emptyEntry = Folders.Items.OfType<Pathwise.Core.BrowserEntry>().Single(e => e.Name == "Empty");
            Folders.SelectedItem = emptyEntry;
            for (int i = 0; i < 100 && IsLoadingView; i++) await Task.Delay(20);
            MiddleFileFilter.IsChecked = true;
            await MiddleFilterTask;
            check(Folders.SelectedItem == null && rightPath == root, "Removing an empty middle selection restores the current folder on the right");
            File.WriteAllText(Path.Combine(empty, "new.txt"), "new");
            RightFileFilter.IsChecked = true;
            await RefreshAsync(false);
            await MiddleFilterTask; await RightFilterTask;
            check(Folders.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "Empty")
                && Contents.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "Empty"),
                "Refresh rechecks a formerly empty branch after a new file appears");
            await NavigateAsync(Path.Combine(branch, "one"));
            await MiddleFilterTask; await RightFilterTask;
            check(Folders.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "two"),
                "Filters keep the next step of a deep file path after navigation");
            MiddleFileFilter.IsChecked = false; RightFileFilter.IsChecked = false;
            await NavigateAsync(root);
            MiddleFileFilter.IsChecked = true; RightFileFilter.IsChecked = true;
            var oldMiddle = MiddleFilterTask; var oldRight = RightFilterTask;
            MiddleFileFilter.IsChecked = false; RightFileFilter.IsChecked = false;
            await NavigateAsync(empty);
            await oldMiddle; await oldRight;
            check(Contents.Items.OfType<Pathwise.Core.BrowserEntry>().Any(e => e.Name == "new.txt"),
                "Cancelled old filter results cannot overwrite a newer folder view");

            var work = new Rect(0, 0, 400, 400);
            var size = new Size(80, 40);
            check(PointerToolTips.Choose(new Point(100, 100), size, work) == new Point(100, 60), "Tooltip first anchors its lower-left corner at the pointer");
            check(PointerToolTips.Choose(new Point(100, 10), size, work) == new Point(100, 10), "Tooltip second uses the upper-left corner near the top edge");
            check(PointerToolTips.Choose(new Point(390, 100), size, work) == new Point(310, 60), "Tooltip third uses the lower-right corner near the right edge");
            check(PointerToolTips.Choose(new Point(390, 10), size, work) == new Point(310, 10), "Tooltip fourth uses the upper-right corner at the top-right edge");
            check(PointerToolTips.Choose(new Point(-100, 500), new Size(200, 40), new Rect(-1920, 0, 1920, 1080)) == new Point(-300, 460),
                "Tooltip placement supports a monitor with negative screen coordinates");
            var button = new Button { ToolTip = "A regular toolbar tooltip" };
            PointerToolTips.Prepare(button);
            check(button.ToolTip is ToolTip { Placement: PlacementMode.Custom, CustomPopupPlacementCallback: not null },
                "Ordinary string tooltips use the common pointer-placement policy");
            var rich = new EntryInfoTip(new("sample.txt", Path.Combine(root, "sample.txt"), false, 0, null));
            check(rich.Placement == PlacementMode.Custom && rich.CustomPopupPlacementCallback != null,
                "Rich file tooltips use the same placement policy");
        }
        finally
        {
            MiddleFileFilter.IsChecked = false; RightFileFilter.IsChecked = false;
            await NavigateAsync(fixture);
        }
    }
}