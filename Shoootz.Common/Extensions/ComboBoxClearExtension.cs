using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Shoootz.Common.Constants;

namespace Shoootz.Common.Extensions;

public static class ComboBoxClearExtension
{
    public static readonly AttachedProperty<bool> IsEnabledProperty = AvaloniaProperty.RegisterAttached<ComboBox, bool>(
        "IsEnabled",
        typeof(ComboBoxClearExtension)
    );

    static ComboBoxClearExtension()
    {
        IsEnabledProperty.Changed.AddClassHandler<ComboBox>(OnIsEnabledChanged);
    }

    public static bool GetIsEnabled(ComboBox element) => element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(ComboBox element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(ComboBox comboBox, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        comboBox.TemplateApplied -= OnTemplateApplied;
        comboBox.KeyDown -= OnKeyDown;

        if (eventArgs.NewValue is true)
        {
            comboBox.TemplateApplied += OnTemplateApplied;
            comboBox.KeyDown += OnKeyDown;
        }
    }

    private static void OnKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (sender is ComboBox { IsDropDownOpen: false } comboBox && eventArgs.Key is Key.Back or Key.Delete)
        {
            comboBox.SelectedItem = null;
            eventArgs.Handled = true;
        }
    }

    private static void OnTemplateApplied(object? sender, TemplateAppliedEventArgs eventArgs)
    {
        if (
            sender is not ComboBox comboBox
            || eventArgs.NameScope.Find<ContentControl>("ContentPresenter") is not { Parent: Grid grid } content
        )
        {
            return;
        }

        Path path = new() { Height = 12, Width = 12 };
        path.Bind(Path.DataProperty, new DynamicResourceExtension(IconKeys.X));

        Border icon = new()
        {
            Child = path,
            Classes = { "icon-action", "clear-icon" },
            HorizontalAlignment = HorizontalAlignment.Right,
            Padding = new Thickness(6),
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = comboBox.SelectedItem is not null,
        };

        icon.PointerPressed += (_, pressed) =>
        {
            comboBox.SelectedItem = null;
            pressed.Handled = true;
        };
        comboBox.SelectionChanged += (_, _) => icon.IsVisible = comboBox.SelectedItem is not null;

        const double iconWidth = 24;
        Thickness padding = comboBox.Padding;
        content.Margin = new Thickness(padding.Left, padding.Top, padding.Right + iconWidth, padding.Bottom);
        grid.Children.Add(icon);
    }
}
