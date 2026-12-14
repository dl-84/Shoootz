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
using Shoootz.Models.Club;
using Shoootz.ViewModels.Data.Clubs;
using Shoootz.Views.Data.Clubs.Dialogs.ClubEditDialog;
using Shoootz.Views.Extensions;

namespace Shoootz.Views.Data.Clubs;

/// <inheritdoc/>
public partial class ClubsView : UserControl
{
    public const string DefaultSortPath = nameof(ClubRowViewModel.Club) + "." + nameof(ClubModel.Name);

    public ClubsView()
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

    private void OnAddIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel viewModel)
        {
            _ = OpenClubDialogAsync(
                string.Empty,
                null,
                LocalizationService.Instance[nameof(Messages.AddClubTitle)],
                nameof(Messages.Add),
                isEdit: false,
                onConfirmed: (name, number) => viewModel.ExecuteCreateClubAsync(name, number)
            );
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel viewModel)
        {
            viewModel.ErrorOccurred += OnErrorOccurred;
            _ = viewModel.LoadClubsAsync();
        }
    }

    private void OnDeleteIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel viewModel)
        {
            _ = OpenConfirmDeleteDialogAsync(viewModel);
        }
    }

    private void OnEditIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel viewModel && viewModel.GetSelectedClub() is { } club)
        {
            _ = OpenEditClubDialogAsync(viewModel, club);
        }
    }

    private void OnErrorOccurred(string message)
    {
        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private void OnRefreshIconPressed(object? sender, RefreshStartedEventArgs e)
    {
        if (DataContext is ClubsViewModel viewModel)
        {
            e.Loading = viewModel.LoadClubsAsync();
        }
    }

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is CheckBox)
        {
            return;
        }

        if ((e.Source as Visual)?.FindAncestorOfType<DataGridRow>() is not { DataContext: ClubRowViewModel row })
        {
            return;
        }

        if (e.ClickCount == 2 && DataContext is ClubsViewModel viewModel)
        {
            row.IsSelected = true;
            _ = OpenEditClubDialogAsync(viewModel, row.Club);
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

    private async Task OpenClubDialogAsync(
        string initialName,
        string? initialNumber,
        string dialogTitle,
        string submitTextKey,
        bool isEdit,
        Func<string, string?, Task> onConfirmed
    )
    {
        ClubEditDialogView editView = new();
        editView.LoadClub(initialName, initialNumber);

        ContentDialog dialog = new()
        {
            DialogContent = editView,
            DialogTitle = dialogTitle,
            IsSubmitEnabled = editView.IsValid,
            SizeToContent = SizeToContent.WidthAndHeight,
            SubmitIcon = Application.Current?.FindResource(isEdit ? IconKeys.Save : IconKeys.Plus) as Geometry,
            SubmitText = LocalizationService.Instance[submitTextKey],
        };
        editView.ValidityChanged += (_, _) => dialog.IsSubmitEnabled = editView.IsValid;

        bool? result = await DialogService.ShowAsync(this, dialog.ShowDialog<bool?>);

        if (result is true)
        {
            await onConfirmed(editView.ClubName, editView.ClubNumber);
        }
    }

    private async Task OpenConfirmDeleteDialogAsync(ClubsViewModel viewModel)
    {
        List<ClubModel> clubs = viewModel.Clubs.Where(row => row.IsSelected).Select(row => row.Club).ToList();

        if (clubs.Count == 0)
        {
            return;
        }

        bool isSingle = clubs.Count == 1;

        object confirmationContent = isSingle
            ? LocalizationService.Instance[nameof(Messages.ConfirmDeleteClubMessage)].Highlight(clubs[0].Name)
            : string.Format(LocalizationService.Instance[nameof(Messages.ConfirmDeleteClubsMessage)], clubs.Count);

        string title = LocalizationService.Instance[
            isSingle ? nameof(Messages.DeleteClubTitle) : nameof(Messages.DeleteClubsTitle)
        ];

        bool confirmed = await DialogService.ShowDeleteConfirmDialogAsync(this, title, confirmationContent);

        if (confirmed)
        {
            await viewModel.ExecuteDeleteSelectedClubsAsync();
        }
    }

    private async Task OpenEditClubDialogAsync(ClubsViewModel viewModel, ClubModel club)
    {
        await OpenClubDialogAsync(
            club.Name,
            club.Number,
            LocalizationService.Instance[nameof(Messages.EditClubTitle)],
            nameof(Messages.Save),
            isEdit: true,
            onConfirmed: (name, number) => viewModel.ExecuteRenameClubAsync(club, name, number)
        );
    }
}
