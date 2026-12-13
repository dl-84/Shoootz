using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Controls.ContentDialog;
using Controls.JsonEditor;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Settings;

namespace Shoootz.Common.Views.Settings;

/// <inheritdoc/>
public partial class DangerZoneCard : UserControl
{
    private DangerZoneCardViewModelBase? _viewModel;

    public DangerZoneCard()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private static JsonEditorControl BuildTextEditor(string content)
    {
        return new JsonEditorControl { IsReadOnly = true, Text = content };
    }

    private async Task DeleteAllAsync(DangerZoneCardViewModelBase viewModel)
    {
        string? error = await DialogService.RunWithWaitingDialogAsync(
            this,
            LocalizationService.Instance[nameof(Messages.DeleteAll)],
            LocalizationService.Instance[nameof(Messages.DeleteAllInProgress)],
            viewModel.ExecuteDeleteSettingsFolderAsync
        );

        if (error is null)
        {
            await OpenDeleteAllDialogAsync();
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.DeleteSettingsFileRequested -= OnDeleteSettingsFileRequested;
            _viewModel.DeleteSettingsFolderRequested -= OnDeleteSettingsFolderRequested;
            _viewModel.ReadSettingsFileFailed -= OnReadSettingsFileFailed;
            _viewModel.SettingsContentRequested -= OnSettingsContentRequested;
        }

        _viewModel = DataContext as DangerZoneCardViewModelBase;

        if (_viewModel is not null)
        {
            _viewModel.DeleteSettingsFileRequested += OnDeleteSettingsFileRequested;
            _viewModel.DeleteSettingsFolderRequested += OnDeleteSettingsFolderRequested;
            _viewModel.ReadSettingsFileFailed += OnReadSettingsFileFailed;
            _viewModel.SettingsContentRequested += OnSettingsContentRequested;
        }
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

        _ = OpenConfirmDialogAsync(LocalizationService.Instance[nameof(Messages.DeleteAll)], message, () =>
            DeleteAllAsync(viewModel)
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
            Application.Current?.FindResource(IconKeys.Trash) as Geometry,
            isDanger: true
        );

        if (confirmed)
        {
            await onConfirmed();
        }
    }

    private async Task OpenDeleteAllDialogAsync() =>
        await DialogService.ShowInfoDialogAsync(
            this,
            LocalizationService.Instance[nameof(Messages.DeleteAll)],
            LocalizationService.Instance[nameof(Messages.DeleteAllSuccessful)]
        );

    private async Task OpenReadSettingsFileFailedDialogAsync(string message)
    {
        await DialogService.ShowErrorDialogAsync(this, message);
    }

    private async Task OpenSettingsContentDialogAsync(string content)
    {
        const double SettingsDialogHeight = 650;
        const double SettingsDialogMargin = 64;
        const double SettingsDialogWidth = 1000;

        await DialogService.ShowAsync(this, window =>
            new ContentDialog
            {
                CopiedToolTip = LocalizationService.Instance[nameof(Messages.Copied)],
                CopyText = content,
                CopyToolTip = LocalizationService.Instance[nameof(Messages.CopyToClipboard)],
                DialogContent = BuildTextEditor(content),
                DialogTitle = LocalizationService.Instance[nameof(Messages.Settings)],
                Height = Math.Min(SettingsDialogHeight, window.ClientSize.Height - SettingsDialogMargin),
                SubmitText = LocalizationService.Instance[nameof(Messages.Close)],
                Width = Math.Min(SettingsDialogWidth, window.ClientSize.Width - SettingsDialogMargin),
            }.ShowDialog(window)
        );
    }
}
