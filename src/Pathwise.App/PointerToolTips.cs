using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;

namespace Pathwise.App;

internal static class PointerToolTips
{
    private static readonly ConditionalWeakTable<ToolTip, object> Configured = new();

    internal static void Register()
    {
        // Configure as soon as a tooltip is assigned, before WPF starts its hover timer.
        foreach (var type in new[] { typeof(FrameworkElement), typeof(FrameworkContentElement) })
        {
            ToolTipService.ToolTipProperty.OverrideMetadata(type,
                new FrameworkPropertyMetadata(null, (owner, e) => { if (e.NewValue != null) ConfigureDelay(owner); }));
            ToolTipService.InitialShowDelayProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(500));
            ToolTipService.BetweenShowDelayProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(0));
        }
        var handler = new ToolTipEventHandler(OnOpening);
        EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipService.ToolTipOpeningEvent, handler);
        EventManager.RegisterClassHandler(typeof(FrameworkContentElement), ToolTipService.ToolTipOpeningEvent, handler);
    }

    internal static void ConfigureDelay(DependencyObject owner)
    {
        if (owner is FrameworkElement element)
            element.SetResourceReference(ToolTipService.InitialShowDelayProperty, "TooltipDelayMilliseconds");
        else if (owner is FrameworkContentElement content)
            content.SetResourceReference(ToolTipService.InitialShowDelayProperty, "TooltipDelayMilliseconds");
        // Every new target must wait, even after another tooltip was already shown.
        owner.SetCurrentValue(ToolTipService.BetweenShowDelayProperty, 0);
    }

    private static void OnOpening(object sender, ToolTipEventArgs e)
    {
        if (sender is not DependencyObject owner || !ReferenceEquals(e.OriginalSource, owner)) return;
        Prepare(owner);
    }

    internal static void Prepare(DependencyObject owner)
    {
        var content = ToolTipService.GetToolTip(owner);
        if (content == null) return;
        var tip = content as ToolTip ?? new ToolTip { Content = content };
        Attach(tip);
        if (!ReferenceEquals(tip, content)) owner.SetCurrentValue(ToolTipService.ToolTipProperty, tip);
    }

    internal static void Attach(ToolTip tip)
    {
        if (!Configured.TryAdd(tip, new object())) return;
        tip.SetResourceReference(Control.BackgroundProperty, "InformationBackgroundBrush");
        tip.SetResourceReference(Control.ForegroundProperty, "TextBrush");
        tip.SetResourceReference(Control.BorderBrushProperty, "LineBrush");
        tip.Placement = PlacementMode.Custom;
        tip.CustomPopupPlacementCallback = (size, _, _) => Place(tip, size);
    }

    internal static Point Choose(Point mouse, Size size, Rect work)
    {
        Point[] candidates =
        [
            new(mouse.X, mouse.Y - size.Height), // Lower left corner at pointer.
            new(mouse.X, mouse.Y),               // Upper left.
            new(mouse.X - size.Width, mouse.Y - size.Height), // Lower right.
            new(mouse.X - size.Width, mouse.Y)   // Upper right.
        ];
        foreach (var point in candidates)
            if (work.Contains(new Rect(point, size))) return point;
        return new Point(Math.Clamp(candidates[0].X, work.Left, Math.Max(work.Left, work.Right - size.Width)),
                         Math.Clamp(candidates[0].Y, work.Top, Math.Max(work.Top, work.Bottom - size.Height)));
    }

    private static CustomPopupPlacement[] Place(ToolTip tip, Size size)
    {
        if (tip.PlacementTarget is not UIElement target || PresentationSource.FromVisual(target)?.CompositionTarget is not { } composition || !GetCursorPos(out var cursor))
            return [new CustomPopupPlacement(new Point(), PopupPrimaryAxis.None)];
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromPoint(cursor, 2), ref monitor))
            return [new CustomPopupPlacement(new Point(), PopupPrimaryAxis.None)];
        var origin = target.PointToScreen(new Point());
        var matrix = composition.TransformFromDevice;
        Point Convert(double x, double y) => matrix.Transform(new Point(x - origin.X, y - origin.Y));
        var mouse = Convert(cursor.X, cursor.Y);
        var work = new Rect(Convert(monitor.Work.Left, monitor.Work.Top), Convert(monitor.Work.Right, monitor.Work.Bottom));
        return [new CustomPopupPlacement(Choose(mouse, size, work), PopupPrimaryAxis.None)];
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(NativePoint point, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
}