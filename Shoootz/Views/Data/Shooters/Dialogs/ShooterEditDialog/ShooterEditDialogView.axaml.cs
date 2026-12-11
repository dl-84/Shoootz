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

    private void FocusInitialControl()
    {
        if (_shooterId is not null)
        {
            if (string.IsNullOrWhiteSpace(LastnameField.Text))
            {
                LastnameField.FocusInput();
                return;
            }

            if (string.IsNullOrWhiteSpace(FirstnameField.Text))
            {
                FirstnameField.FocusInput();
                return;
            }

            if (!IsBirthyearValid)
            {
                BirthyearField.FocusInput();
                return;
            }

            if (ClubComboBox.SelectedItem is not string)
            {
                ClubComboBox.Focus(NavigationMethod.Tab);
                return;
            }
        }

        RadioButton selectedRadioButton = GetSelectedGender() switch
        {
            GenderType.Female => FemaleRadioButton,
            GenderType.Diverse => DiverseRadioButton,
            _ => MaleRadioButton,
        };
        selectedRadioButton.Focus(NavigationMethod.Tab);
    }

    private GenderType GetSelectedGender()
    {
        if (FemaleRadioButton.IsChecked == true)
        {
            return GenderType.Female;
        }

        return DiverseRadioButton.IsChecked == true ? GenderType.Diverse : GenderType.Male;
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
        FocusInitialControl();
    }
}
