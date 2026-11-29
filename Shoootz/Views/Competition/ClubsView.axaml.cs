using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Controls.ContentDialog;
using Controls.FormField;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Club;
using Shoootz.ViewModels.Competition;
using Shoootz.Views.Extensions;

namespace Shoootz.Views.Competition;

/// <inheritdoc/>
public partial class ClubsView : UserControl
{
    public ClubsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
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

    private void OnClubRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (
            DataContext is ClubsViewModel viewModel
            && (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>() is { DataContext: ClubModel club }
        )
        {
            _ = OpenEditClubDialogAsync(viewModel, club);
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel viewModel)
        {
            viewModel.ErrorOccurred += OnErrorOccurred;
        }
    }

    private void OnDeleteIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel { SelectedClub: { } club })
        {
            _ = OpenConfirmDeleteDialogAsync(club);
        }
    }

    private void OnEditIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ClubsViewModel { SelectedClub: { } club } viewModel)
        {
            _ = OpenEditClubDialogAsync(viewModel, club);
        }
    }

    private void OnErrorOccurred(string message)
    {
        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private async Task OpenConfirmDeleteDialogAsync(ClubModel club)
    {
        if (DataContext is not ClubsViewModel viewModel)
        {
            return;
        }

        bool confirmed = await DialogService.ShowDeleteConfirmDialogAsync(
            this,
            LocalizationService.Instance[nameof(Messages.DeleteClubTitle)],
            LocalizationService.Instance[nameof(Messages.ConfirmDeleteClubMessage)].Highlight(club.Name)
        );

        if (confirmed)
        {
            await viewModel.ExecuteDeleteClubAsync(club);
        }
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
        if (DataContext is not ClubsViewModel viewModel)
        {
            return;
        }

        FormFieldControl numberField = new()
        {
            AllowedPattern = "[0-9]",
            Label = LocalizationService.Instance[nameof(Messages.ClubNumber)],
            MaxLength = 50,
            Text = initialNumber,
            Width = 400,
        };

        FormFieldControl nameField = new()
        {
            Label = LocalizationService.Instance[nameof(Messages.Name)],
            MaxLength = 255,
            Text = initialName,
            Width = 400,
        };

        StackPanel dialogContent = new() { Children = { numberField, nameField }, Spacing = 12 };

        ContentDialog dialog = new()
        {
            DialogContent = dialogContent,
            DialogTitle = dialogTitle,
            IsSubmitEnabled = !string.IsNullOrWhiteSpace(initialName),
            SizeToContent = SizeToContent.WidthAndHeight,
            SubmitIcon = Application.Current?.FindResource(isEdit ? "SaveOutlineIcon" : "PlusOutlineIcon") as Geometry,
            SubmitText = LocalizationService.Instance[submitTextKey],
        };

        nameField.PropertyChanged += (_, args) =>
        {
            if (args.Property == FormFieldControl.TextProperty)
            {
                dialog.IsSubmitEnabled = !string.IsNullOrWhiteSpace(nameField.Text);
            }
        };

        bool? result = await DialogService.ShowAsync(this, dialog.ShowDialog<bool?>);

        if (result is true)
        {
            await onConfirmed(nameField.Text ?? string.Empty, numberField.Text);
        }
        else if (isEdit)
        {
            viewModel.SelectedClub = null;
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
