using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.Views;
using Shoootz.ViewModels;

namespace Shoootz.Views;

/// <inheritdoc/>
public partial class MainWindow : MainWindowBase
{
    public MainWindow()
    {
        InitializeComponent();
    }

    protected override ListBox NavigationList => NavList;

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

    private void OnDbStatusDialogRequested(bool isUpdate)
    {
        if (DataContext is MainWindowViewModel mainWindowViewModel)
        {
            _ = OpenDbStatusDialogAsync(mainWindowViewModel, isUpdate);
        }
    }

    private async Task OpenDbStatusDialogAsync(MainWindowViewModel mainWindowViewModel, bool isUpdate)
    {
        bool applyAction = await DialogService.ShowDbStatusDialogAsync(this, isUpdate);

        if (!applyAction)
        {
            return;
        }

        string waitingTitle = LocalizationService.Instance[
            isUpdate ? nameof(Messages.ApplyDbUpdate) : nameof(Messages.InitializeDb)
        ];

        await DialogService.RunWithWaitingDialogAsync(
            this,
            waitingTitle,
            LocalizationService.Instance[nameof(Messages.DbInitializing)],
            mainWindowViewModel.ApplyDbUpdateAsync
        );
    }
}
