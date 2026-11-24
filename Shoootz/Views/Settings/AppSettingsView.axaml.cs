using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Controls.InfoDialog;
using Controls.InfoDialog.Enum;
using Controls.WaitingDialog;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.ViewModels;
using Shoootz.ViewModels.Settings;

namespace Shoootz.Views.Settings;

/// <inheritdoc/>
public partial class AppSettingsView : UserControl
{
    private WaitingDialog? _waitingDialog;

    public AppSettingsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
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
            viewModel.DbInitializeCompleted += OnDbInitializeCompleted;
            viewModel.DbInitializeStarted += OnDbInitializeStarted;
            viewModel.DbStatusDialogRequested += OnDbStatusDialogRequested;
            viewModel.ReceiverConnectCompleted += OnReceiverConnectCompleted;
            viewModel.ReceiverConnectStarted += OnReceiverConnectStarted;
        }
    }

    private void OnDbInitializeCompleted(bool success, string? errorMessage)
    {
        if (TopLevel.GetTopLevel(this) is Window { DataContext: MainWindowViewModel mainWindowViewModel })
        {
            mainWindowViewModel.IsDialogOpen = false;

            if (success)
            {
                _ = mainWindowViewModel.CheckDbConnectionAsync();
            }
        }

        _waitingDialog?.Close();
        _waitingDialog = null;

        _ = OpenDbInitializeDialogAsync(success, errorMessage);
    }

    private void OnDbInitializeStarted()
    {
        if (TopLevel.GetTopLevel(this) is not Window window)
        {
            return;
        }

        if (window.DataContext is MainWindowViewModel mainWindowViewModel)
        {
            mainWindowViewModel.IsDialogOpen = true;
        }

        _waitingDialog = new WaitingDialog
        {
            DialogTitle = LocalizationService.Instance[Messages.InitializeDb],
            Message = LocalizationService.Instance[Messages.DbInitializing],
        };

        _ = _waitingDialog.ShowDialog(window);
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

    private void OnReceiverConnectCompleted()
    {
        if (TopLevel.GetTopLevel(this) is Window { DataContext: MainWindowViewModel mainWindowViewModel })
        {
            mainWindowViewModel.IsDialogOpen = false;
        }

        _waitingDialog?.Close();
        _waitingDialog = null;
    }

    private void OnReceiverConnectStarted()
    {
        if (TopLevel.GetTopLevel(this) is not Window window)
        {
            return;
        }

        if (window.DataContext is MainWindowViewModel mainWindowViewModel)
        {
            mainWindowViewModel.IsDialogOpen = true;
        }

        _waitingDialog = new WaitingDialog
        {
            DialogTitle = LocalizationService.Instance[Messages.Connect],
            Message = LocalizationService.Instance[Messages.Connecting],
        };

        _ = _waitingDialog.ShowDialog(window);
    }

    private async Task OpenConnectionTestDialogAsync(bool success, string? errorMessage) =>
        await OpenResultDialogAsync(
            LocalizationService.Instance[Messages.TestConnection],
            success,
            LocalizationService.Instance[Messages.ConnectionSuccessful],
            errorMessage
        );

    private async Task OpenDbInitializeDialogAsync(bool success, string? errorMessage) =>
        await OpenResultDialogAsync(
            LocalizationService.Instance[Messages.InitializeDb],
            success,
            LocalizationService.Instance[Messages.DbInitializeSuccessful],
            errorMessage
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
        await DialogService.ShowAsync(
            this,
            window =>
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
