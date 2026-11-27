using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private readonly SemaphoreSlim countSlots = new(2);
    private CancellationTokenSource? hoverCancellation;
    private ListViewItem? hoverItem;
    private ToolTip? folderTip;

    private void CancelFolderHover()
    {
        var cancellation = hoverCancellation;
        hoverCancellation = null;
        cancellation?.Cancel();
        hoverItem = null;
        if (folderTip != null) folderTip.IsOpen = false;
        folderTip = null;
    }
    private void FolderHover_Move(object sender, MouseEventArgs e)
    {
        var item = ClosestContainer<ListViewItem>(e.OriginalSource as DependencyObject);
        if (ReferenceEquals(item, hoverItem)) return;
        CancelFolderHover();
        if (item?.DataContext is not BrowserEntry { IsDirectory: true, IsParent: false } entry || e.LeftButton == MouseButtonState.Pressed || dragInProgress) return;
        hoverItem = item;
        var cancellation = new CancellationTokenSource();
        hoverCancellation = cancellation;
        _ = ShowFolderCountAsync(item, entry, cancellation);
    }
    private async Task ShowFolderCountAsync(ListViewItem item, BrowserEntry entry, CancellationTokenSource cancellation)
    {
        ToolTip? tip = null;
        bool acquired = false;
        try
        {
            await Task.Delay(tooltipDelayMilliseconds, cancellation.Token);
            if (closing || !ReferenceEquals(item, hoverItem) || dragInProgress) return;
            tip = new ToolTip { Content = "Wird ermittelt …", PlacementTarget = item, Placement = PlacementMode.MousePoint, StaysOpen = true };
            PointerToolTips.Attach(tip);
            folderTip = tip;
            tip.IsOpen = true;
            await countSlots.WaitAsync(cancellation.Token);
            acquired = true;
            var result = await Task.Run(() => FolderCounter.Count(entry.FullPath, cancellation.Token, showHidden: showHidden, showSystem: showSystem), cancellation.Token);
            if (!cancellation.IsCancellationRequested && ReferenceEquals(item, hoverItem) && !closing) tip.Content = result.Text;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            if (tip != null && !cancellation.IsCancellationRequested) tip.Content = "Anzahl konnte nicht ermittelt werden.";
        }
        finally
        {
            if (acquired) countSlots.Release();
            if (ReferenceEquals(hoverCancellation, cancellation)) hoverCancellation = null;
            cancellation.Dispose();
        }
    }
}
