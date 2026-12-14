using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Controls.ContentDialog;
using Controls.SiteActionBar;
using Controls.Viewer;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Club;
using Shoootz.Models.ResultSheets;
using Shoootz.ViewModels.Data.Clubs;
using Shoootz.ViewModels.Evaluation.ClubResult;
using Shoootz.ViewModels.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;
using Shoootz.Views.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;

namespace Shoootz.Views.Evaluation.ClubResult;

/// <inheritdoc/>
public partial class ClubResultView : UserControl
{
    public const string DefaultSortPath = nameof(ClubRowViewModel.Club) + "." + nameof(ClubModel.Name);

    private bool _isResultDialogOpen;

    public ClubResultView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        ClubsDataGrid.AddHandler(PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        ClubsDataGrid
            .Columns.Single(column => column.SortMemberPath == DefaultSortPath)
            .Sort(ListSortDirection.Ascending);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ClubResultViewModel viewModel)
        {
            viewModel.ErrorOccurred += OnErrorOccurred;
            _ = viewModel.LoadClubsAsync();
        }
    }

    private void OnErrorOccurred(string message)
    {
        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private void OnPrintResultIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ClubResultViewModel { SelectedRow: { } row } viewModel)
        {
            _ = OpenClubResultDialogAsync(viewModel, row.Club);
        }
    }

    private void OnRefreshIconPressed(object? sender, RefreshStartedEventArgs e)
    {
        if (DataContext is ClubResultViewModel viewModel)
        {
            e.Loading = viewModel.LoadClubsAsync();
        }
    }

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (
            e.ClickCount == 2
            && DataContext is ClubResultViewModel viewModel
            && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>() is { DataContext: ClubRowViewModel row }
        )
        {
            _ = OpenClubResultDialogAsync(viewModel, row.Club);
        }
    }

    private async Task OpenClubResultDialogAsync(ClubResultViewModel viewModel, ClubModel club)
    {
        if (_isResultDialogOpen)
        {
            return;
        }

        _isResultDialogOpen = true;

        try
        {
            if (await viewModel.GetShotsForClubAsync(club.Id) is not { } shots)
            {
                return;
            }

            ClubShotSelectionDialogViewModel shotSelection = new(shots);

            bool? isEvaluating = await ShowShotSelectionDialogAsync(shotSelection);

            if (
                isEvaluating == true
                && await viewModel.CreateResultDocumentAsync(club, shotSelection.SelectedShots) is { } document
            )
            {
                OpenViewer(club, document);
            }
        }
        finally
        {
            _isResultDialogOpen = false;
        }
    }

    private void OpenViewer(ClubModel club, ResultSheetDocumentModel documents)
    {
        Viewer viewer = new()
        {
            Culture = LocalizationService.Instance.CurrentCulture,
            Document = documents.Pdf,
            Images = documents.Images,
            PrintImagesProvider = documents.CreatePrintImagesAsync,
            Subject = club.Name,
        };

        viewer.OperationFailed += (_, exception) => OnErrorOccurred(exception.Message);
        viewer.ShowOnScreenOf(TopLevel.GetTopLevel(this)!);
    }

    private async Task<bool?> ShowShotSelectionDialogAsync(ClubShotSelectionDialogViewModel shotSelection)
    {
        ContentDialog dialog = new()
        {
            DialogContent = new ClubShotSelectionDialogView { DataContext = shotSelection },
            DialogTitle = LocalizationService.Instance[nameof(Messages.SelectShots)],
            Height = 480,
            SubmitIcon = Application.Current?.FindResource(IconKeys.ChartLine) as Geometry,
            SubmitText = LocalizationService.Instance[nameof(Messages.Evaluate)],
            Width = DialogSizes.Width,
        };

        dialog.Bind(
            ContentDialog.IsSubmitEnabledProperty,
            new Binding(nameof(shotSelection.IsAnyCompetitionSelected)) { Source = shotSelection }
        );

        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && shotSelection.IsAnyCompetitionSelected)
            {
                dialog.Close(true);
                e.Handled = true;
            }
        };

        return await DialogService.ShowAsync(this, dialog.ShowDialog<bool?>);
    }
}
