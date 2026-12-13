using System;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Shoootz.Models.Shooter;
using Shoootz.ViewModels.Data.Shooters;

namespace Shoootz.Views.Controls;

internal partial class ShooterListControl : UserControl
{
    public const string DefaultSortPath = nameof(ShooterRowViewModel.Shooter) + "." + nameof(ShooterModel.Lastname);

    internal static readonly StyledProperty<bool> IsAllSelectedProperty = AvaloniaProperty.Register<
        ShooterListControl,
        bool
    >(nameof(IsAllSelected), defaultBindingMode: BindingMode.TwoWay);

    internal static readonly StyledProperty<bool> IsMultiSelectVisibleProperty = AvaloniaProperty.Register<
        ShooterListControl,
        bool
    >(nameof(IsMultiSelectVisible));

    internal static readonly StyledProperty<bool> IsSingleSelectVisibleProperty = AvaloniaProperty.Register<
        ShooterListControl,
        bool
    >(nameof(IsSingleSelectVisible));

    internal static readonly StyledProperty<IEnumerable?> ItemsProperty = AvaloniaProperty.Register<
        ShooterListControl,
        IEnumerable?
    >(nameof(Items));

    internal static readonly StyledProperty<ShooterRowViewModel?> SelectedItemProperty = AvaloniaProperty.Register<
        ShooterListControl,
        ShooterRowViewModel?
    >(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public ShooterListControl()
    {
        InitializeComponent();
        ShooterDataGrid.AddHandler(PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
    }

    internal event EventHandler<ShooterModel>? RowDoubleTapped;

    internal bool IsAllSelected
    {
        get => GetValue(IsAllSelectedProperty);
        set => SetValue(IsAllSelectedProperty, value);
    }

    internal bool IsMultiSelectVisible
    {
        get => GetValue(IsMultiSelectVisibleProperty);
        set => SetValue(IsMultiSelectVisibleProperty, value);
    }

    internal bool IsSingleSelectVisible
    {
        get => GetValue(IsSingleSelectVisibleProperty);
        set => SetValue(IsSingleSelectVisibleProperty, value);
    }

    internal IEnumerable? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    internal ShooterRowViewModel? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        ShooterDataGrid
            .Columns.Single(column => column.SortMemberPath == DefaultSortPath)
            .Sort(ListSortDirection.Ascending);
    }

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is CheckBox)
        {
            return;
        }

        if ((e.Source as Visual)?.FindAncestorOfType<DataGridRow>() is not { DataContext: ShooterRowViewModel row })
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            row.IsSelected = IsMultiSelectVisible;
            RowDoubleTapped?.Invoke(this, row.Shooter);
            e.Handled = IsMultiSelectVisible;
            return;
        }

        if (IsMultiSelectVisible && e.ClickCount == 1)
        {
            row.IsSelected = !row.IsSelected;
            e.Handled = true;
        }
    }
}
