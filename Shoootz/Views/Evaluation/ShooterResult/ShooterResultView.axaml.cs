using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Controls.ContentDialog;
using Controls.SiteActionBar;
using Controls.Viewer;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets;
using Shoootz.Models.Shooter;
using Shoootz.ViewModels.Data.Shooters;
using Shoootz.ViewModels.Evaluation.ShooterResult;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;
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
            _ = viewModel.LoadShootersAsync();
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

    private void OnRefreshIconPressed(object? sender, RefreshStartedEventArgs e)
    {
        if (DataContext is ShooterResultViewModel viewModel)
        {
            e.Loading = viewModel.LoadShootersAsync();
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

            if (
                isEvaluating == true
                && await viewModel.CreateResultDocumentAsync(row.Shooter, shotSelection.SelectedShots) is { } document
            )
            {
                OpenViewer(row.Shooter, document);
            }
        }
        finally
        {
            _isResultDialogOpen = false;
        }
    }

    private void OpenViewer(ShooterModel shooter, ResultSheetDocumentModel documents)
    {
        Viewer viewer = new()
        {
            Culture = LocalizationService.Instance.CurrentCulture,
            Document = documents.Pdf,
            Images = documents.Images,
            PrintImagesProvider = documents.CreatePrintImagesAsync,
            Subject = $"{shooter.Lastname} {shooter.Firstname}",
        };

        viewer.OperationFailed += (_, exception) => OnErrorOccurred(exception.Message);
        viewer.ShowOnScreenOf(TopLevel.GetTopLevel(this)!);
    }

    private async Task<bool?> ShowShotSelectionDialogAsync(ShotSelectionDialogViewModel shotSelection)
    {
        ContentDialog dialog = new()
        {
            DialogContent = new ShotSelectionDialogView { DataContext = shotSelection },
            DialogTitle = LocalizationService.Instance[nameof(Messages.SelectShots)],
            Height = 480,
            SubmitIcon = Application.Current?.FindResource(IconKeys.ChartLine) as Geometry,
            SubmitText = LocalizationService.Instance[nameof(Messages.Evaluate)],
            Width = DialogSizes.Width,
        };

        dialog.Bind(
            ContentDialog.IsSubmitEnabledProperty,
            new Binding(nameof(shotSelection.IsAnyDisciplineSelected)) { Source = shotSelection }
        );

        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && shotSelection.IsAnyDisciplineSelected)
            {
                dialog.Close(true);
                e.Handled = true;
            }
        };

        return await DialogService.ShowAsync(this, dialog.ShowDialog<bool?>);
    }
}
