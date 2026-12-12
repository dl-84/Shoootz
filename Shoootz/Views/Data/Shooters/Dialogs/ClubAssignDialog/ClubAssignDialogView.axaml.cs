using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Views.Data.Shooters.Dialogs.ClubAssignDialog;

/// <inheritdoc/>
public partial class ClubAssignDialogView : UserControl
{
    public ClubAssignDialogView()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        ClubComboBox.SelectionChanged += OnClubSelectionChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal bool IsValid => ClubComboBox.SelectedItem is string;

    internal string? SelectedClub => ClubComboBox.SelectedItem as string;

    internal void SetClubOptions(IEnumerable<string> clubNames)
    {
        ClubComboBox.ItemsSource = clubNames;
    }

    internal void SetSelectedShooterCount(int count)
    {
        string messageKey =
            count == 1 ? nameof(Messages.AssignClubSelectedShooter) : nameof(Messages.AssignClubSelectedShooters);

        SelectedShootersText.Text = string.Format(LocalizationService.Instance[messageKey], count);
    }

    private void OnClubSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        ClubComboBox.Focus(NavigationMethod.Tab);
    }
}
