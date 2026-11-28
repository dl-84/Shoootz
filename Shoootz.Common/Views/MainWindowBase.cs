using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.LogicalTree;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.ViewModels;
using Shoootz.Common.ViewModels.Interface;

namespace Shoootz.Common.Views;

public abstract class MainWindowBase : Window
{
    protected MainWindowBase()
    {
        Closing += OnClosing;
        DataContextChanged += OnDataContextChanged;
    }

    public bool AllowClose { get; set; }

    protected abstract ListBox NavigationList { get; }

    protected void OnNavSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (
            e.AddedItems.Count > 0
            && e.AddedItems[0] is ListBoxItem { Tag: Enum page }
            && DataContext is INavigationHost navigationHost
            && !page.Equals(navigationHost.CurrentNavigationPageType)
        )
        {
            _ = HandleNavigationRequestAsync(navigationHost, page);
        }
    }

    private async Task HandleExitRequestAsync()
    {
        bool? runInBackground = await DialogService.ShowExitAppDialogAsync(this);

        switch (runInBackground)
        {
            case true:
                Hide();
                break;

            case false:
                AllowClose = true;
                (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
                break;
        }
    }

    private async Task HandleNavigationRequestAsync(INavigationHost navigationHost, Enum page)
    {
        if (
            navigationHost.CurrentPage is IHasUnsavedChanges { IsSaveEnabled: true }
            && !await DialogService.ShowUnsavedChangesDialogAsync(this)
        )
        {
            SyncSelectedNavItem(navigationHost);
            return;
        }

        navigationHost.NavigateTo(page);
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (AllowClose)
        {
            return;
        }

        e.Cancel = true;
        _ = HandleExitRequestAsync();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is not INavigationHost navigationHost)
        {
            return;
        }

        navigationHost.PropertyChanged += OnNavigationHostPropertyChanged;
        SyncSelectedNavItem(navigationHost);
    }

    private void OnNavigationHostPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName
                is nameof(INavigationHost.CurrentNavigationPageType)
                    or nameof(INavigationHost.IsNavbarEnabled)
            && DataContext is INavigationHost navigationHost
        )
        {
            SyncSelectedNavItem(navigationHost);
        }
    }

    private void SyncSelectedNavItem(INavigationHost navigationHost)
    {
        if (!navigationHost.IsNavbarEnabled)
        {
            NavigationList.SelectedItem = null;
            return;
        }

        ListBoxItem? match = NavigationList
            .GetLogicalDescendants()
            .OfType<ListBoxItem>()
            .FirstOrDefault(item => navigationHost.CurrentNavigationPageType.Equals(item.Tag));

        if (match is not null)
        {
            NavigationList.SelectedItem = match;
        }
    }
}
