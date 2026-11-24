using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels;
using Shoootz.Common.Views;
using Shoootz.ViewModels;
using Shoootz.Views.Types;

namespace Shoootz.Views;

/// <inheritdoc/>
public partial class MainWindow : MainWindowBase
{
    public MainWindow()
    {
        InitializeComponent();

        DataContextChanged += OnDataContextChanged;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (DataContext is not MainWindowViewModel mainWindowViewModel)
        {
            return;
        }

        mainWindowViewModel.DbStatusDialogRequested += OnDbStatusDialogRequested;
        _ = mainWindowViewModel.CheckPendingMigrationsAsync();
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

    private void OnDbStatusDialogRequested(bool isUpdate)
    {
        if (DataContext is MainWindowViewModel mainWindowViewModel)
        {
            _ = OpenDbStatusDialogAsync(mainWindowViewModel, isUpdate);
        }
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

    private async Task OpenDbStatusDialogAsync(MainWindowViewModel mainWindowViewModel, bool isUpdate)
    {
        bool applyAction = await DialogService.ShowDbStatusDialogAsync(this, isUpdate);

        if (!applyAction)
        {
            return;
        }

        string waitingTitle = LocalizationService.Instance[isUpdate ? Messages.ApplyDbUpdate : Messages.InitializeDb];

        await DialogService.RunWithWaitingDialogAsync(
            this,
            waitingTitle,
            LocalizationService.Instance[Messages.DbInitializing],
            mainWindowViewModel.ApplyDbUpdateAsync
        );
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
