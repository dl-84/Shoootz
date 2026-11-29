using System;
using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.VisualTree;
using Shoootz.Models.Shooter;

namespace Shoootz.Views.Controls;

internal partial class ShooterListControl : UserControl
{
    internal static readonly StyledProperty<IEnumerable?> ItemsProperty = AvaloniaProperty.Register<
        ShooterListControl,
        IEnumerable?
    >(nameof(Items));

    internal static readonly StyledProperty<ShooterModel?> SelectedItemProperty = AvaloniaProperty.Register<
        ShooterListControl,
        ShooterModel?
    >(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public ShooterListControl()
    {
        InitializeComponent();
    }

    internal event EventHandler<ShooterModel>? RowDoubleTapped;

    internal IEnumerable? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    internal ShooterModel? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    private void OnRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>() is { DataContext: ShooterModel shooter })
        {
            RowDoubleTapped?.Invoke(this, shooter);
        }
    }
}
