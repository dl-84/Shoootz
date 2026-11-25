using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Controls.InfoDialog;
using Controls.InfoDialog.Enum;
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

    private void OnCommandIconPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Path { Tag: ICommand command })
        {
            command.Execute(null);
        }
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

    private async Task OpenConnectionTestDialogAsync(bool success, string? errorMessage) =>
        await OpenResultDialogAsync(
            LocalizationService.Instance[Messages.TestConnection],
            success,
            LocalizationService.Instance[Messages.ConnectionSuccessful],
            errorMessage
        );

    private async Task OpenDbInitializeDialogAsync() =>
        await OpenResultDialogAsync(
            LocalizationService.Instance[Messages.InitializeDb],
            true,
            LocalizationService.Instance[Messages.DbInitializeSuccessful],
            null
        );

    private async Task OpenDbStatusDialogAsync(AppSettingsViewModel viewModel)
    {
        bool applyAction = await DialogService.ShowDbStatusDialogAsync(this, viewModel.IsDbUpdateAvailable);

        if (applyAction)
        {
            viewModel.InitializeDbCommand.Execute(null);
        }
    }

    private async Task OpenResultDialogAsync(string title, bool success, string successMessage, string? errorMessage)
    {
        await DialogService.ShowAsync(this, window =>
            new InfoDialog
            {
                DialogTitle = title,
                IconType = success ? IconType.Info : IconType.Warning,
                Message = success
                    ? successMessage
                    : errorMessage ?? LocalizationService.Instance[Messages.ConnectionFailed],
            }.ShowDialog(window)
        );
    }
}
