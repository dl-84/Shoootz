using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Controls.ContentDialog;
using Controls.SiteActionBar;
using Shoootz.Common.Constants;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Shooter;
using Shoootz.ViewModels.Data.Shooters;
using Shoootz.Views.Data.Shooters.Dialogs.ClubAssignDialog;
using Shoootz.Views.Data.Shooters.Dialogs.ShooterEditDialog;
using Shoootz.Views.Extensions;

namespace Shoootz.Views.Data.Shooters;

/// <inheritdoc/>
public partial class ShootersView : UserControl
{
    public ShootersView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnAddIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShootersViewModel viewModel)
        {
            _ = OpenShooterDialogAsync(null, viewModel);
        }
    }

    private void OnAssignClubIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShootersViewModel viewModel)
        {
            _ = OpenAssignClubDialogAsync(viewModel);
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ShootersViewModel viewModel)
        {
            viewModel.ErrorOccurred += OnErrorOccurred;
            _ = viewModel.LoadShootersAsync();
        }
    }

    private void OnDeleteIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShootersViewModel viewModel)
        {
            _ = OpenConfirmDeleteDialogAsync(viewModel);
        }
    }

    private void OnEditIconPressed(object? sender, EventArgs e)
    {
        if (DataContext is ShootersViewModel viewModel && viewModel.GetSelectedShooter() is { } shooter)
        {
            _ = OpenShooterDialogAsync(shooter, viewModel);
        }
    }

    private void OnErrorOccurred(string message)
    {
        _ = DialogService.ShowErrorDialogAsync(this, message);
    }

    private void OnRefreshIconPressed(object? sender, RefreshStartedEventArgs e)
    {
        if (DataContext is ShootersViewModel viewModel)
        {
            e.Loading = viewModel.LoadShootersAsync();
        }
    }

    private void OnShooterRowDoubleTapped(object? sender, ShooterModel shooter)
    {
        if (DataContext is ShootersViewModel viewModel)
        {
            _ = OpenShooterDialogAsync(shooter, viewModel);
        }
    }

    private async Task OpenAssignClubDialogAsync(ShootersViewModel viewModel)
    {
        int selectedCount = viewModel.Shooters.Count(row => row.IsSelected);

        if (selectedCount == 0)
        {
            return;
        }

        List<string> clubNames = await viewModel.GetClubNamesAsync();

        ClubAssignDialogView assignView = new();
        assignView.SetClubOptions(clubNames);
        assignView.SetSelectedShooterCount(selectedCount);

        await DialogService.ShowAsync(this, window =>
        {
            ContentDialog dialog = new()
            {
                DialogContent = assignView,
                DialogTitle = LocalizationService.Instance[nameof(Messages.AssignClubTitle)],
                IsSubmitEnabled = assignView.IsValid,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitAction = async () =>
                {
                    await viewModel.ExecuteAssignClubAsync(assignView.SelectedClub!);
                    return null;
                },
                SubmitIcon = Application.Current?.FindResource(IconKeys.Save) as Geometry,
                SubmitText = LocalizationService.Instance[nameof(Messages.Assign)],
            };
            assignView.ValidityChanged += (_, _) => dialog.IsSubmitEnabled = assignView.IsValid;

            return dialog.ShowDialog<bool?>(window);
        });
    }

    private async Task OpenConfirmDeleteDialogAsync(ShootersViewModel viewModel)
    {
        List<ShooterModel> shooters = viewModel
            .Shooters.Where(row => row.IsSelected)
            .Select(row => row.Shooter)
            .ToList();

        if (shooters.Count == 0)
        {
            return;
        }

        int count = shooters.Count;
        bool isSingle = count == 1;

        object confirmationContent = isSingle
            ? LocalizationService
                .Instance[nameof(Messages.ConfirmDeleteShooterMessage)]
                .Highlight($"{shooters[0].Firstname} {shooters[0].Lastname}".Trim())
            : string.Format(LocalizationService.Instance[nameof(Messages.ConfirmDeleteShootersMessage)], count);

        ToggleSwitch deleteShotsToggle = new()
        {
            OffContent = null,
            OnContent = null,
            VerticalAlignment = VerticalAlignment.Center,
        };

        Grid.SetColumn(deleteShotsToggle, 1);

        Grid deleteShotsRow = new()
        {
            Children =
            {
                new StackPanel
                {
                    Children =
                    {
                        new TextBlock
                        {
                            Classes = { "settings-row-label" },
                            Text = LocalizationService.Instance[nameof(Messages.Shots)],
                        },
                        new TextBlock
                        {
                            Classes = { "settings-row-description" },
                            Text = LocalizationService.Instance[nameof(Messages.AlsoDelete)],
                        },
                    },
                    Spacing = 4,
                    VerticalAlignment = VerticalAlignment.Center,
                },
                deleteShotsToggle,
            },
            Classes = { "settings-row" },
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        };

        string title = LocalizationService.Instance[
            isSingle ? nameof(Messages.DeleteShooterTitle) : nameof(Messages.DeleteShootersTitle)
        ];

        bool confirmed = await DialogService.ShowDeleteConfirmDialogAsync(
            this,
            title,
            confirmationContent,
            deleteShotsRow
        );

        if (confirmed)
        {
            await viewModel.ExecuteDeleteSelectedShootersAsync(deleteShotsToggle.IsChecked ?? false);
        }
    }

    private async Task OpenShooterDialogAsync(ShooterModel? shooter, ShootersViewModel viewModel)
    {
        bool isEdit = shooter is not null;

        List<string> clubNames = await viewModel.GetClubNamesAsync();

        ShooterModel editingShooter = shooter ?? new ShooterModel();

        ShooterEditDialogView editView = new();
        editView.SetClubOptions(clubNames);
        editView.LoadShooter(editingShooter);

        await DialogService.ShowAsync(this, window =>
        {
            ContentDialog dialog = new()
            {
                DialogContent = editView,
                DialogTitle = LocalizationService.Instance[
                    isEdit ? nameof(Messages.EditShooterTitle) : nameof(Messages.AddShooterTitle)
                ],
                IsSubmitEnabled = editView.IsValid,
                SizeToContent = SizeToContent.WidthAndHeight,
                SubmitAction = () => viewModel.ExecuteSaveShooterAsync(editView.BuildShooter(), !isEdit),
                SubmitIcon = Application.Current?.FindResource(isEdit ? IconKeys.Save : IconKeys.Plus) as Geometry,
                SubmitText = LocalizationService.Instance[isEdit ? nameof(Messages.Save) : nameof(Messages.Add)],
            };
            editView.ValidityChanged += (_, _) =>
            {
                dialog.ErrorText = null;
                dialog.IsSubmitEnabled = editView.IsValid;
            };

            return dialog.ShowDialog<bool?>(window);
        });
    }
}
