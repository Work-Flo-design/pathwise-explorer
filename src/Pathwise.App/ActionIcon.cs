using System.Windows;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;

public static class ActionIcon
{
    public static BrowserEntry FolderEntry { get; } = new("Ordner", "", true, null, null);

    public static readonly DependencyProperty GlyphProperty = DependencyProperty.RegisterAttached(
        "Glyph", typeof(string), typeof(ActionIcon),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.Inherits, ApplyLabelTemplate));

    public static string GetGlyph(DependencyObject control) => (string)control.GetValue(GlyphProperty);
    public static void SetGlyph(DependencyObject control, string value) => control.SetValue(GlyphProperty, value);

    private static void ApplyLabelTemplate(DependencyObject control, DependencyPropertyChangedEventArgs args)
    {
        if (control is Button button && args.NewValue is string { Length: > 0 })
            button.SetResourceReference(ContentControl.ContentTemplateProperty, "ActionLabel");
    }

    public const string Pin = "\uE718";
    public const string Refresh = "\uE72C";
    public const string Copy = "\uE8C8";
    public const string Cut = "\uE8C6";
    public const string Paste = "\uE77F";
    public const string Rename = "\uE8AC";
    public const string Delete = "\uE74D";
    public const string Up = "\uE70E";
    public const string Down = "\uE70D";
    public const string Reset = "\uE7A7";
    public const string Split = "\uE90E";
    public const string Window = "\uE8A7";
    public const string Settings = "\uE713";
    public const string Help = "\uE897";
    public const string Confirm = "\uE73E";
    public const string Close = "\uE711";
    public const string Search = "\uE721";
    public const string Download = "\uE896";
    public const string Later = "\uE823";
    public const string Folder = "\uE8B7";
}
