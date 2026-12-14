using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Controls.ContentDialog;
using Controls.SiteActionBar;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Error;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.ViewModels.Data.Shots;
using Shoootz.Views.Data.Shots.Dialogs.ShotDialog;

namespace Shoootz.Views.Data.Shots;

/// <inheritdoc/>
public partial class ShotsView : UserControl
{
    public const string DefaultSortPath = nameof(ShotRowViewModel.Shot) + "." + nameof(ShotModel.ShotDateTime);

    public ShotsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        ShotsDataGrid.AddHandler(PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        ShotsDataGrid
            .Columns.Single(column => column.SortMemberPath == DefaultSortPath)
            .Sort(ListSortDirection.Descending);
    }

    private void OnAddIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShotsViewModel viewModel)
        {
            _ = OpenManualShotEntryDialogAsync(viewModel);
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ShotsViewModel viewModel)
        {
            viewModel.ErrorOccurred += OnErrorOccurred;
            viewModel.IntegrityIssuesFound += OnIntegrityIssuesFound;
            _ = viewModel.ExecuteRefreshAsync();
        }
    }

    private void OnDeleteIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShotsViewModel viewModel)
        {
            _ = OpenConfirmDeleteDialogAsync(viewModel);
        }
    }

    private void OnEditIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShotsViewModel { } viewModel && viewModel.GetSelectedShots() is { Count: > 0 } shots)
        {
            _ = OpenShotEditDialogAsync(viewModel, shots);
        }
    }

    private void OnErrorOccurred(string message)
    {
        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private void OnIntegrityIssuesFound(List<ShotIntegrityError> issues)
    {
        string message = string.Format(
            LocalizationService.Instance[
                issues.Count == 1
                    ? nameof(Messages.ShotIntegrityIssueMessage)
                    : nameof(Messages.ShotIntegrityIssuesMessage)
            ],
            issues.Count
        );

        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private void OnRefreshIconPressed(object? sender, RefreshStartedEventArgs e)
    {
        if (DataContext is ShotsViewModel viewModel)
        {
            e.Loading = viewModel.ExecuteRefreshAsync();
        }
    }

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is CheckBox)
        {
            return;
        }

        if ((e.Source as Visual)?.FindAncestorOfType<DataGridRow>() is not { DataContext: ShotRowViewModel row })
        {
            return;
        }

        if (e.ClickCount == 2 && DataContext is ShotsViewModel viewModel)
        {
            row.IsSelected = true;
            _ = OpenShotEditDialogAsync(viewModel, [row.Shot]);
            e.Handled = true;
            return;
        }

        if (e.ClickCount != 1)
        {
            return;
        }

        row.IsSelected = !row.IsSelected;
        e.Handled = true;
    }

    private async Task OpenConfirmDeleteDialogAsync(ShotsViewModel viewModel)
    {
        int count = viewModel.Shots.Count(row => row.IsSelected);

        if (count == 0)
        {
            return;
        }

        bool isSingle = count == 1;
        string title = LocalizationService.Instance[
            isSingle ? nameof(Messages.DeleteShotTitle) : nameof(Messages.DeleteShotsTitle)
        ];
        string message = isSingle
            ? LocalizationService.Instance[nameof(Messages.ConfirmDeleteShotMessage)]
            : string.Format(LocalizationService.Instance[nameof(Messages.ConfirmDeleteShotsMessage)], count);

        bool confirmed = await DialogService.ShowDeleteConfirmDialogAsync(this, title, message);

        if (confirmed)
        {
            await viewModel.ExecuteDeleteSelectedShotsAsync();
        }
    }

    private async Task OpenManualShotEntryDialogAsync(ShotsViewModel viewModel)
    {
        List<ShooterModel> shooters = await viewModel.GetShootersAsync();

        ShotDialogView entryView = new();
        entryView.SetCompetitionOptions(await viewModel.GetCompetitionsAsync());
        entryView.SetShooterOptions(shooters);

        await DialogService.ShowAsync(this, window =>
        {
            ContentDialog dialog = new()
            {
                DialogContent = entryView,
                DialogTitle = LocalizationService.Instance[nameof(Messages.AddShotTitle)],
                IsSubmitEnabled = entryView.IsValid,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitAction = () => viewModel.ExecuteSaveManualShotsAsync(entryView.BuildShots()),
                SubmitIcon = Application.Current?.FindResource(IconKeys.Plus) as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Add)],
            };
            entryView.ValidityChanged += (_, _) =>
            {
                dialog.ErrorText = entryView.ValidationMessage;
                dialog.IsSubmitEnabled = entryView.IsValid;
            };

            return dialog.ShowDialog<bool?>(window);
        });
    }

    private async Task OpenShotEditDialogAsync(ShotsViewModel viewModel, List<ShotModel> shots)
    {
        List<ShooterModel> shooters = await viewModel.GetShootersAsync();

        ShotDialogView editView = new();
        editView.SetCompetitionOptions(await viewModel.GetCompetitionsAsync());
        editView.SetShooterOptions(shooters);
        editView.LoadShots(shots);

        await DialogService.ShowAsync(this, window =>
        {
            ContentDialog dialog = new()
            {
                DialogContent = editView,
                DialogTitle = LocalizationService.Instance[
                    shots.Count == 1 ? nameof(Messages.EditShotTitle) : nameof(Messages.EditShotsTitle)
                ],
                IsSubmitEnabled = editView.IsValid,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitAction = () => viewModel.ExecuteEditShotsAsync(editView.BuildChangedShots()),
                SubmitIcon = Application.Current?.FindResource(IconKeys.Save) as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Save)],
            };
            editView.ValidityChanged += (_, _) =>
            {
                dialog.ErrorText = editView.ValidationMessage;
                dialog.IsSubmitEnabled = editView.IsValid;
            };

            return dialog.ShowDialog<bool?>(window);
        });
    }
}
