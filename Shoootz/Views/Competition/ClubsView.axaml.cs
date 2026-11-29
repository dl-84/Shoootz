using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
 using Avalonia.Layout;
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
        ClubsListBox.AddHandler(InputElement.PointerPressedEvent, OnRowPointerPressed, RoutingStrategies.Tunnel);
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

    private void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is CheckBox)
        {
            return;
        }

        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>() is not { DataContext: ClubRowViewModel row })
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
        FormFieldControl numberField = new()
        {
            AllowedPattern = "[0-9]",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Label = LocalizationService.Instance[nameof(Messages.ClubNumber)],
            MaxLength = 50,
            Text = initialNumber,
            Width = double.NaN,
        };

        FormFieldControl nameField = new()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Label = LocalizationService.Instance[nameof(Messages.Name)],
            MaxLength = 255,
            Text = initialName,
            Width = double.NaN,
        };

        StackPanel dialogContent = new() { Children = { numberField, nameField }, Spacing = 12 };

        ContentDialog dialog = new()
        {
            DialogContent = dialogContent,
            DialogTitle = dialogTitle,
            IsSubmitEnabled = !string.IsNullOrWhiteSpace(initialName),
            SizeToContent = SizeToContent.Height,
            SubmitIcon = Application.Current?.FindResource(isEdit ? "SaveOutlineIcon" : "PlusOutlineIcon") as Geometry,
            SubmitText = LocalizationService.Instance[submitTextKey],
            Width = 480,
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
            : new TextBlock
            {
                Text = string.Format(
                    LocalizationService.Instance[nameof(Messages.ConfirmDeleteClubsMessage)],
                    clubs.Count
                ),
                TextWrapping = TextWrapping.Wrap,
            };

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
