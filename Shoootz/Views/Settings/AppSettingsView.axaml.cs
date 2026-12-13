using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.ViewModels;
using Shoootz.ViewModels.Settings;

namespace Shoootz.Views.Settings;

/// <inheritdoc/>
public partial class AppSettingsView : UserControl
{
    public AppSettingsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // Not in OnDataContextChanged, the status dialog needs the view to be in the window.
        if (DataContext is AppSettingsViewModel viewModel)
        {
            _ = viewModel.InitializePageAsync();
        }
    }

    private async Task ConnectReceiverAsync(AppSettingsViewModel viewModel)
    {
        await DialogService.RunWithWaitingDialogAsync(
            this,
            LocalizationService.Instance[Messages.Connect],
            LocalizationService.Instance[Messages.Connecting],
            viewModel.ConnectReceiverAsync
        );
    }

    private async Task InitializeDbAsync(AppSettingsViewModel viewModel)
    {
        string? error = await DialogService.RunWithWaitingDialogAsync(
            this,
            LocalizationService.Instance[Messages.InitializeDb],
            LocalizationService.Instance[Messages.DbInitializing],
            viewModel.InitializeDatabaseAsync
        );

        if (error is not null)
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is Window { DataContext: MainWindowViewModel mainWindowViewModel })
        {
            _ = mainWindowViewModel.CheckDbConnectionAsync();
        }

        await OpenDbInitializeDialogAsync();
    }

    private void OnConnectionTestCompleted(bool success, string? errorMessage)
    {
        _ = OpenConnectionTestDialogAsync(success, errorMessage);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is AppSettingsViewModel viewModel)
        {
            viewModel.ConnectionTestCompleted += OnConnectionTestCompleted;
            viewModel.DbInitializeRequested += OnDbInitializeRequested;
            viewModel.DbStatusDialogRequested += OnDbStatusDialogRequested;
            viewModel.ReceiverConnectRequested += OnReceiverConnectRequested;
        }
    }

    private void OnDbInitializeRequested()
    {
        if (DataContext is AppSettingsViewModel viewModel)
        {
            _ = InitializeDbAsync(viewModel);
        }
    }

    private void OnDbStatusButtonClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AppSettingsViewModel { IsDbUpToDate: false } viewModel)
        {
            _ = OpenDbStatusDialogAsync(viewModel);
        }
    }

    private void OnDbStatusDialogRequested()
    {
        if (DataContext is AppSettingsViewModel viewModel)
        {
            _ = OpenDbStatusDialogAsync(viewModel);
        }
    }

    private void OnReceiverConnectRequested()
    {
        if (DataContext is AppSettingsViewModel viewModel)
        {
            _ = ConnectReceiverAsync(viewModel);
        }
    }

    private async Task OpenConnectionTestDialogAsync(bool success, string? errorMessage)
    {
        if (success)
        {
            await DialogService.ShowInfoDialogAsync(
                this,
                LocalizationService.Instance[Messages.TestConnection],
                LocalizationService.Instance[Messages.ConnectionSuccessful]
            );
        }
        else
        {
            await DialogService.ShowErrorDialogAsync(
                this,
                errorMessage ?? LocalizationService.Instance[Messages.ConnectionFailed]
            );
        }
    }

    private async Task OpenDbInitializeDialogAsync() =>
        await DialogService.ShowInfoDialogAsync(
            this,
            LocalizationService.Instance[Messages.InitializeDb],
            LocalizationService.Instance[Messages.DbInitializeSuccessful]
        );

    private async Task OpenDbStatusDialogAsync(AppSettingsViewModel viewModel)
    {
        bool applyAction = await DialogService.ShowDbStatusDialogAsync(this, viewModel.IsDbUpdateAvailable);

        if (applyAction)
        {
            viewModel.InitializeDbCommand.Execute(null);
        }
    }
}
