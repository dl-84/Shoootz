using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Controls.FormField;
using Shoootz.Models.Shooter;

namespace Shoootz.Views.Data.Shooters.Dialogs.ShooterEditDialog;

/// <inheritdoc/>
public partial class ShooterEditDialogView : UserControl
{
    private string? _shooterId;

    public ShooterEditDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        BirthyearField.PropertyChanged += OnFieldPropertyChanged;
        ClubComboBox.SelectionChanged += OnClubSelectionChanged;
        FirstnameField.PropertyChanged += OnFieldPropertyChanged;
        LastnameField.PropertyChanged += OnFieldPropertyChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal bool IsValid
    {
        get
        {
            int currentYear = DateTime.Now.Year;

            bool isBirthyearValid =
                int.TryParse(BirthyearField.Text, out int birthyear)
                && birthyear >= currentYear - 100
                && birthyear <= currentYear;

            return isBirthyearValid
                && ClubComboBox.SelectedItem is string
                && !string.IsNullOrWhiteSpace(FirstnameField.Text)
                && !string.IsNullOrWhiteSpace(LastnameField.Text);
        }
    }

    internal ShooterModel BuildShooter()
    {
        int.TryParse(BirthyearField.Text, out int birthyear);

        return new ShooterModel
        {
            Birthyear = birthyear,
            Club = ClubComboBox.SelectedItem as string,
            Firstname = FirstnameField.Text,
            Gender = GetSelectedGender(),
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

        GenderType gender = shooter.Gender ?? GenderType.Male;
        MaleRadioButton.IsChecked = gender == GenderType.Male;
        FemaleRadioButton.IsChecked = gender == GenderType.Female;
        DiverseRadioButton.IsChecked = gender == GenderType.Diverse;
    }

    internal void SetClubOptions(IEnumerable<string> clubNames)
    {
        ClubComboBox.ItemsSource = clubNames;
    }

    private GenderType GetSelectedGender()
    {
        if (FemaleRadioButton.IsChecked == true)
        {
            return GenderType.Female;
        }

        if (DiverseRadioButton.IsChecked == true)
        {
            return GenderType.Diverse;
        }

        return GenderType.Male;
    }

    private void OnClubSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFieldPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == FormFieldControl.TextProperty)
        {
            ValidityChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        MaleRadioButton.Focus(NavigationMethod.Tab);
    }
}
