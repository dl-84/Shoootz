using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Controls.ContentDialog;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Shooter;
using Shoootz.ViewModels.Data.Shooters;
using Shoootz.ViewModels.Evaluation.ShooterResult;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;
using Shoootz.Views.Evaluation.ShooterResult.Dialogs.ShotSelectionDetailDialog;
using Shoootz.Views.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

namespace Shoootz.Views.Evaluation.ShooterResult;

/// <inheritdoc/>
public partial class ShooterResultView : UserControl
{
    private bool _isResultDialogOpen;

    public ShooterResultView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ShooterResultViewModel viewModel)
        {
            viewModel.ErrorOccurred += OnErrorOccurred;
        }
    }

    private void OnErrorOccurred(string message)
    {
        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private void OnPrintResultIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShooterResultViewModel { SelectedRow: { } row } viewModel)
        {
            _ = OpenShooterResultDialogAsync(viewModel, row);
        }
    }

    private void OnShooterRowDoubleTapped(object? sender, ShooterModel shooter)
    {
        if (DataContext is ShooterResultViewModel { SelectedRow: { } row } viewModel)
        {
            _ = OpenShooterResultDialogAsync(viewModel, row);
        }
    }

    private async Task OpenShooterResultDialogAsync(ShooterResultViewModel viewModel, ShooterRowViewModel row)
    {
        if (_isResultDialogOpen)
        {
            return;
        }

        _isResultDialogOpen = true;

        try
        {
            if (await viewModel.GetShotsForShooterAsync(row.Shooter.Id!) is not { } shots)
            {
                return;
            }

            ShotSelectionDialogViewModel shotSelection = new(shots);

            bool? isEvaluating = await ShowShotSelectionDialogAsync(shotSelection);

            while (isEvaluating == false)
            {
                isEvaluating = await ShowShotSelectionDetailDialogAsync(shotSelection);

                if (isEvaluating == false)
                {
                    isEvaluating = await ShowShotSelectionDialogAsync(shotSelection);
                }
            }

            if (isEvaluating == true)
            {
                await viewModel.OpenResultSheetAsync(row.Shooter, shotSelection.SelectedShots);
            }
        }
        finally
        {
            _isResultDialogOpen = false;
        }
    }

    private async Task<bool?> ShowShotSelectionDetailDialogAsync(ShotSelectionDialogViewModel shotSelection)
    {
        ContentDialog dialog = new()
        {
            DialogContent = new ShotSelectionDetailDialogView { DataContext = shotSelection },
            DialogTitle = LocalizationService.Instance[nameof(Messages.DetailSelection)],
            Height = 650,
            IsSubmitEnabled = shotSelection.IsAnyShotSelected,
            SecondaryIcon = Application.Current?.FindResource("ArrowLeftOutlineIcon") as Geometry,
            SecondaryText = LocalizationService.Instance[nameof(Messages.Back)],
            SubmitIcon = Application.Current?.FindResource("ChartLineOutlineIcon") as Geometry,
            SubmitText = LocalizationService.Instance[nameof(Messages.Evaluate)],
            Width = 1280,
        };
        dialog.SecondaryRequested += (_, _) => dialog.Close(false);

        void UpdateButtonStates(object? sender, PropertyChangedEventArgs e)
        {
            dialog.IsSubmitEnabled = shotSelection.IsAnyShotSelected;
        }

        shotSelection.PropertyChanged += UpdateButtonStates;
        bool? result = await DialogService.ShowAsync(this, dialog.ShowDialog<bool?>);
        shotSelection.PropertyChanged -= UpdateButtonStates;

        return result;
    }

    private async Task<bool?> ShowShotSelectionDialogAsync(ShotSelectionDialogViewModel shotSelection)
    {
        ContentDialog dialog = new()
        {
            DialogContent = new ShotSelectionDialogView { DataContext = shotSelection },
            DialogTitle = LocalizationService.Instance[nameof(Messages.SelectShots)],
            Height = 432,
            IsSecondaryEnabled = shotSelection.IsAnyDaySelected,
            IsSubmitEnabled = shotSelection.IsAnyShotSelected,
            SecondaryIcon = Application.Current?.FindResource("FileTextOutlineIcon") as Geometry,
            SecondaryText = LocalizationService.Instance[nameof(Messages.Details)],
            SubmitIcon = Application.Current?.FindResource("ChartLineOutlineIcon") as Geometry,
            SubmitText = LocalizationService.Instance[nameof(Messages.Evaluate)],
            Width = 560,
        };
        dialog.SecondaryRequested += (_, _) => dialog.Close(false);

        void UpdateButtonStates(object? sender, PropertyChangedEventArgs e)
        {
            dialog.IsSecondaryEnabled = shotSelection.IsAnyDaySelected;
            dialog.IsSubmitEnabled = shotSelection.IsAnyShotSelected;
        }

        shotSelection.PropertyChanged += UpdateButtonStates;
        bool? result = await DialogService.ShowAsync(this, dialog.ShowDialog<bool?>);
        shotSelection.PropertyChanged -= UpdateButtonStates;

        return result;
    }
}
