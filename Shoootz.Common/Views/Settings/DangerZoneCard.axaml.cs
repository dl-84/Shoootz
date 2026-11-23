using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Controls.ContentDialog;
using Controls.InfoDialog;
using Controls.InfoDialog.Enum;
using Controls.JsonEditor;
using Controls.WaitingDialog;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Settings;

namespace Shoootz.Common.Views.Settings;

/// <inheritdoc/>
public partial class DangerZoneCard : UserControl
{
    private DangerZoneCardViewModelBase? _viewModel;

    private WaitingDialog? _waitingDialog;

    public DangerZoneCard()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private static JsonEditorControl BuildTextEditor(string content)
    {
        return new JsonEditorControl { IsReadOnly = true, Text = content };
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.DeleteAllCompleted -= OnDeleteAllCompleted;
            _viewModel.DeleteAllStarted -= OnDeleteAllStarted;
            _viewModel.DeleteSettingsFileRequested -= OnDeleteSettingsFileRequested;
            _viewModel.DeleteSettingsFolderRequested -= OnDeleteSettingsFolderRequested;
            _viewModel.ReadSettingsFileFailed -= OnReadSettingsFileFailed;
            _viewModel.SettingsContentRequested -= OnSettingsContentRequested;
        }

        _viewModel = DataContext as DangerZoneCardViewModelBase;

        if (_viewModel is not null)
        {
            _viewModel.DeleteAllCompleted += OnDeleteAllCompleted;
            _viewModel.DeleteAllStarted += OnDeleteAllStarted;
            _viewModel.DeleteSettingsFileRequested += OnDeleteSettingsFileRequested;
            _viewModel.DeleteSettingsFolderRequested += OnDeleteSettingsFolderRequested;
            _viewModel.ReadSettingsFileFailed += OnReadSettingsFileFailed;
            _viewModel.SettingsContentRequested += OnSettingsContentRequested;
        }
    }

    private void OnDeleteAllCompleted(bool success, string? errorMessage)
    {
        _waitingDialog?.Close();
        _waitingDialog = null;

        _ = OpenDeleteAllDialogAsync(success, errorMessage);
    }

    private void OnDeleteAllStarted()
    {
        if (TopLevel.GetTopLevel(this) is not Window window)
        {
            return;
        }

        _waitingDialog = new WaitingDialog
        {
            DialogTitle = LocalizationService.Instance[nameof(Messages.DeleteAll)],
            Message = LocalizationService.Instance[nameof(Messages.DeleteAllInProgress)],
        };

        _ = _waitingDialog.ShowDialog(window);
    }

    private void OnDeleteSettingsFileRequested()
    {
        _ = OpenConfirmDialogAsync(
            LocalizationService.Instance[nameof(Messages.DeleteSettingsFile)],
            LocalizationService.Instance[nameof(Messages.ConfirmDeleteSettingsFileMessage)],
            () =>
            {
                _viewModel?.ExecuteDeleteSettingsFile();

                return Task.CompletedTask;
            }
        );
    }

    private void OnDeleteSettingsFolderRequested()
    {
        if (_viewModel is not { } viewModel)
        {
            return;
        }

        string message = LocalizationService.Instance[
            viewModel.HasAdditionalDeleteFolderCleanup
                ? nameof(Messages.ConfirmDeleteAllWithDatabaseMessage)
                : nameof(Messages.ConfirmDeleteAllMessage)
        ];

        _ = OpenConfirmDialogAsync(
            LocalizationService.Instance[nameof(Messages.DeleteAll)],
            message,
            () => viewModel.ExecuteDeleteSettingsFolderAsync()
        );
    }

    private void OnReadSettingsFileFailed(string message)
    {
        _ = OpenReadSettingsFileFailedDialogAsync(message);
    }

    private void OnSettingsContentRequested(string content)
    {
        _ = OpenSettingsContentDialogAsync(content);
    }

    private async Task OpenConfirmDialogAsync(string title, string message, Func<Task> onConfirmed)
    {
        bool confirmed = await DialogService.ShowConfirmDialogAsync(
            this,
            title,
            message,
            LocalizationService.Instance[nameof(Messages.Delete)],
            Application.Current?.FindResource("TrashOutlineIcon") as Geometry,
            isDanger: true
        );

        if (confirmed)
        {
            await onConfirmed();
        }
    }

    private async Task OpenDeleteAllDialogAsync(bool success, string? errorMessage)
    {
        await DialogService.ShowAsync(
            this,
            window =>
                new InfoDialog
                {
                    DialogTitle = LocalizationService.Instance[nameof(Messages.DeleteAll)],
                    IconType = success ? IconType.Info : IconType.Warning,
                    Message = success
                        ? LocalizationService.Instance[nameof(Messages.DeleteAllSuccessful)]
                        : errorMessage ?? LocalizationService.Instance[nameof(Messages.Error)],
                }.ShowDialog(window)
        );
    }

    private async Task OpenReadSettingsFileFailedDialogAsync(string message)
    {
        await DialogService.ShowErrorDialogAsync(this, message);
    }

    private async Task OpenSettingsContentDialogAsync(string content)
    {
        const double SettingsDialogHeight = 650;
        const double SettingsDialogMargin = 64;
        const double SettingsDialogWidth = 1000;

        await DialogService.ShowAsync(
            this,
            window =>
                new ContentDialog
                {
                    CopyText = content,
                    DialogContent = BuildTextEditor(content),
                    DialogTitle = LocalizationService.Instance[nameof(Messages.Settings)],
                    Height = Math.Min(SettingsDialogHeight, window.ClientSize.Height - SettingsDialogMargin),
                    Width = Math.Min(SettingsDialogWidth, window.ClientSize.Width - SettingsDialogMargin),
                }.ShowDialog(window)
        );
    }
}
