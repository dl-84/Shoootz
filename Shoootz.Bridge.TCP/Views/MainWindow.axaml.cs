using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Shoootz.Bridge.TCP.ViewModels;
using Shoootz.Bridge.TCP.Views.Types;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.ViewModels;
using Shoootz.Common.Views;

namespace Shoootz.Bridge.TCP.Views;

/// <inheritdoc/>
public partial class MainWindow : MainWindowBase
{
    public MainWindow()
    {
        InitializeComponent();

        DataContextChanged += OnDataContextChanged;
    }

    private async Task HandleNavigationRequestAsync(MainWindowViewModel mainWindowViewModel, NavigationPageType page)
    {
        if (
            mainWindowViewModel.CurrentPage is IHasUnsavedChanges { IsSaveEnabled: true }
            && !await DialogService.ShowUnsavedChangesDialogAsync(this)
        )
        {
            SyncSelectedNavItem(mainWindowViewModel.CurrentNavigationPageType);
            return;
        }

        mainWindowViewModel.NavigateTo(page);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel mainWindowViewModel)
        {
            return;
        }

        mainWindowViewModel.PropertyChanged += OnViewModelPropertyChanged;
        SyncSelectedNavItem(mainWindowViewModel.CurrentNavigationPageType);
    }

    private void OnNavSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (
            e.AddedItems.Count > 0
            && e.AddedItems[0] is ListBoxItem { Tag: NavigationPageType page }
            && DataContext is MainWindowViewModel mainWindowViewModel
            && page != mainWindowViewModel.CurrentNavigationPageType
        )
        {
            _ = HandleNavigationRequestAsync(mainWindowViewModel, page);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName == nameof(MainWindowViewModel.CurrentNavigationPageType)
            && DataContext is MainWindowViewModel mainWindowViewModel
        )
        {
            SyncSelectedNavItem(mainWindowViewModel.CurrentNavigationPageType);
        }
    }

    private void SyncSelectedNavItem(NavigationPageType pageType)
    {
        ListBoxItem? match = NavList
            .GetLogicalDescendants()
            .OfType<ListBoxItem>()
            .FirstOrDefault(item => item.Tag is NavigationPageType tag && tag == pageType);

        if (match is not null)
        {
            NavList.SelectedItem = match;
        }
    }
}
