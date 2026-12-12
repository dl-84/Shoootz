using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Shoootz.Models.Shooter;

namespace Shoootz.Views.Data.Shooters.Dialogs.ShooterEditDialog;

/// <inheritdoc/>
public partial class ShooterEditDialogView : UserControl
{
    private TextBox? _clubSearchBox;
    private Border? _clubSearchClearButton;
    private Path? _clubSearchIcon;
    private string? _shooterId;

    public ShooterEditDialogView()
    {
        InitializeComponent();
        GenderComboBox.ItemsSource = new[] { GenderType.Male, GenderType.Female, GenderType.Diverse };
        GenderComboBox.SelectedItem = GenderType.Male;

        Loaded += OnLoaded;
        BirthyearField.TextChanged += OnFieldTextChanged;
        ClubComboBox.AddHandler(KeyDownEvent, OnClubKeyDown, RoutingStrategies.Tunnel);
        ClubComboBox.DropDownOpened += OnClubDropDownOpened;
        ClubComboBox.SelectionChanged += OnClubSelectionChanged;
        ClubComboBox.TemplateApplied += OnClubTemplateApplied;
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

    private static bool MatchesSearch(string clubName, string filter)
    {
        return filter
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(token => clubName.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private void ApplyClubFilter()
    {
        string filter = _clubSearchBox?.Text ?? string.Empty;
        int index = 0;

        foreach (object? item in ClubComboBox.Items)
        {
            if (item is string clubName && ClubComboBox.ContainerFromIndex(index) is { } container)
            {
                container.IsVisible = MatchesSearch(clubName, filter);
            }

            index++;
        }
    }

    private ComboBoxItem? GetFirstVisibleClubContainer()
    {
        for (int index = 0; index < ClubComboBox.ItemCount; index++)
        {
            if (ClubComboBox.ContainerFromIndex(index) is ComboBoxItem { IsVisible: true } container)
            {
                return container;
            }
        }

        return null;
    }

    private void OnClubDropDownOpened(object? sender, EventArgs e)
    {
        TextBox? searchBox = _clubSearchBox;

        if (searchBox is null)
        {
            return;
        }

        searchBox.Text = string.Empty;
        ApplyClubFilter();
        Dispatcher.UIThread.Post(() => searchBox.Focus(), DispatcherPriority.Input);
    }

    private void OnClubKeyDown(object? sender, KeyEventArgs e)
    {
        if (
            e.Key == Key.Up
            && ClubComboBox.IsDropDownOpen
            && e.Source is ComboBoxItem item
            && item == GetFirstVisibleClubContainer()
        )
        {
            _clubSearchBox?.Focus();
            e.Handled = true;
        }
    }

    private void OnClubSearchClearPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_clubSearchBox is null)
        {
            return;
        }

        _clubSearchBox.Text = string.Empty;
        _clubSearchBox.Focus();
        e.Handled = true;
    }

    private void OnClubSearchKeyDown(object? sender, KeyEventArgs e)
    {
        ComboBoxItem? firstVisible = GetFirstVisibleClubContainer();

        if (e.Key == Key.Down && firstVisible is not null)
        {
            firstVisible.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && firstVisible?.DataContext is string clubName)
        {
            ClubComboBox.SelectedItem = clubName;
            ClubComboBox.IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnClubSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        bool hasText = !string.IsNullOrEmpty(_clubSearchBox?.Text);

        if (_clubSearchIcon is not null)
        {
            _clubSearchIcon.IsVisible = !hasText;
        }

        if (_clubSearchClearButton is not null)
        {
            _clubSearchClearButton.IsVisible = hasText;
        }

        ApplyClubFilter();
    }

    private void OnClubSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnClubTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        _clubSearchBox = e.NameScope.Find<TextBox>("ClubSearchBox");
        _clubSearchClearButton = e.NameScope.Find<Border>("ClubSearchClearButton");
        _clubSearchIcon = e.NameScope.Find<Path>("ClubSearchIcon");

        if (_clubSearchBox is not null)
        {
            _clubSearchBox.KeyDown += OnClubSearchKeyDown;
            _clubSearchBox.TextChanged += OnClubSearchTextChanged;
        }

        if (_clubSearchClearButton is not null)
        {
            _clubSearchClearButton.PointerPressed += OnClubSearchClearPressed;
        }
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
