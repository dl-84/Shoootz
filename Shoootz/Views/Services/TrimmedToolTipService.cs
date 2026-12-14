using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Shoootz.Views.Services;

internal static class TrimmedToolTipService
{
    public static readonly AttachedProperty<bool> OnlyWhenTrimmedProperty = AvaloniaProperty.RegisterAttached<
        TextBlock,
        bool
    >("OnlyWhenTrimmed", typeof(TrimmedToolTipService));

    static TrimmedToolTipService()
    {
        OnlyWhenTrimmedProperty.Changed.AddClassHandler<TextBlock>(OnOnlyWhenTrimmedChanged);
    }

    public static bool GetOnlyWhenTrimmed(TextBlock element) => element.GetValue(OnlyWhenTrimmedProperty);

    public static void SetOnlyWhenTrimmed(TextBlock element, bool value) =>
        element.SetValue(OnlyWhenTrimmedProperty, value);

    private static void OnOnlyWhenTrimmedChanged(TextBlock textBlock, AvaloniaPropertyChangedEventArgs e)
    {
        ToolTip.RemoveToolTipOpeningHandler(textBlock, OnToolTipOpening);

        if (e.NewValue is true)
        {
            ToolTip.AddToolTipOpeningHandler(textBlock, OnToolTipOpening);
        }
    }

    private static void OnToolTipOpening(object? sender, CancelRoutedEventArgs e)
    {
        if (sender is TextBlock textBlock && !textBlock.TextLayout.TextLines.Any(line => line.HasCollapsed))
        {
            e.Cancel = true;
        }
    }
}
