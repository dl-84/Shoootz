using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Shoootz.Models.Shooter;

namespace Shoootz.Views.Data.Shooters.Dialogs.ShooterEditDialog;

/// <inheritdoc/>
public partial class ShooterEditDialogView : UserControl
{
    private string? _shooterId;

    public ShooterEditDialogView()
    {
        InitializeComponent();
        GenderComboBox.ItemsSource = new[] { GenderType.Male, GenderType.Female, GenderType.Diverse };
        GenderComboBox.SelectedItem = GenderType.Male;

        Loaded += OnLoaded;
        BirthyearField.TextChanged += OnFieldTextChanged;
        ClubComboBox.SelectionChanged += OnClubSelectionChanged;
        FirstnameField.TextChanged += OnFieldTextChanged;
        LastnameField.TextChanged += OnFieldTextChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal bool IsValid =>
        IsBirthyearValid
        && ClubComboBox.SelectedItem is string
        && !string.IsNullOrWhiteSpace(FirstnameField.Text)
        && !string.IsNullOrWhiteSpace(LastnameField.Text);

    private bool IsBirthyearValid
    {
        get
        {
            int currentYear = DateTime.Now.Year;

            return int.TryParse(BirthyearField.Text, out int birthyear)
                && birthyear >= currentYear - 100
                && birthyear <= currentYear;
        }
    }

    internal ShooterModel BuildShooter()
    {
        int birthyear = int.TryParse(BirthyearField.Text, out int parsedBirthyear) ? parsedBirthyear : 0;

        return new ShooterModel
        {
            Birthyear = birthyear,
            Club = ClubComboBox.SelectedItem as string,
            Firstname = FirstnameField.Text,
            Gender = GenderComboBox.SelectedItem as GenderType? ?? GenderType.Male,
            Id = _shooterId,
            Lastname = LastnameField.Text,
        };
    }

    internal void LoadShooter(ShooterModel shooter)
    {
        _shooterId = shooter.Id;
        LastnameField.Text = shooter.Lastname;
        FirstnameField.Text = shooter.Firstname;
        BirthyearField.Text = shooter.Birthyear == 0 ? null : shooter.Birthyear.ToString();
        ClubComboBox.SelectedItem = shooter.Club;
        GenderComboBox.SelectedItem = shooter.Gender ?? GenderType.Male;
    }

    internal void SetClubOptions(IEnumerable<string> clubNames)
    {
        ClubComboBox.ItemsSource = clubNames;
    }

    private void OnClubSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFieldTextChanged(object? sender, TextChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        LastnameField.Focus();
        LastnameField.CaretIndex = LastnameField.Text?.Length ?? 0;
    }
}
