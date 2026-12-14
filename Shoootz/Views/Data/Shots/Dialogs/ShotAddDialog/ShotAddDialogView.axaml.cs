using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Controls.TimeInput;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.DisagOriginUpdMessage;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ManualShots;
using Shoootz.Views.Extensions;

namespace Shoootz.Views.Data.Shots.Dialogs.ShotAddDialog;

/// <inheritdoc/>
public partial class ShotAddDialogView : UserControl
{
    private readonly TextBox[] _distanceFields;

    private readonly TextBox[] _seriesFields;

    private readonly TextBox[] _shotFields;

    public ShotAddDialogView()
    {
        InitializeComponent();

        _distanceFields = [DistanceField1, DistanceField2, DistanceField3, DistanceField4];
        _seriesFields = [SeriesField1, SeriesField2, SeriesField3, SeriesField4];
        _shotFields = [ShotField1, ShotField2, ShotField3, ShotField4];

        string distanceText = LocalizationService.Instance[nameof(Messages.Distance)];
        string seriesText = LocalizationService.Instance[nameof(Messages.Series)];
        string shotText = LocalizationService.Instance[nameof(Messages.Shot)];

        for (int index = 0; index < _seriesFields.Length; index++)
        {
            _distanceFields[index].PlaceholderText = distanceText;
            _seriesFields[index].PlaceholderText = $"{seriesText} {index + 1}";
            _shotFields[index].PlaceholderText = shotText;

            _distanceFields[index].AddHandler(TextInputEvent, OnDistanceTextInput, RoutingStrategies.Tunnel);
            _shotFields[index].AddHandler(TextInputEvent, OnShotTextInput, RoutingStrategies.Tunnel);

            _distanceFields[index].TextChanged += OnFieldTextChanged;
            _seriesFields[index].TextChanged += OnFieldTextChanged;
            _shotFields[index].TextChanged += OnFieldTextChanged;
        }

        foreach (TextBox entryField in _distanceFields.Concat(_seriesFields).Concat(_shotFields))
        {
            entryField.ContextFlyout = null;
            entryField.AddHandler(TextBox.PastingFromClipboardEvent, OnPastingFromClipboard);
        }

        DiscTypeComboBox.ItemsSource = new[]
        {
            DisagDiscType.LG,
            DisagDiscType.LP,
            DisagDiscType.LGA,
            DisagDiscType.LPA,
        };
        DiscTypeComboBox.SelectedItem = DisagDiscType.LG;
        ShotDatePicker.SelectedDate = DateTime.Today;
        TimeField.Time = TimeOnly.FromDateTime(DateTime.Now);

        Loaded += OnLoaded;
        DiscTypeComboBox.SelectionChanged += OnComboBoxSelectionChanged;
        ShooterComboBox.SearchTextSelector = item =>
            item is ShooterModel shooter ? $"{shooter.Lastname} {shooter.Firstname}" : string.Empty;
        ShooterComboBox.SelectionChanged += OnComboBoxSelectionChanged;
        CompetitionComboBox.SearchTextSelector = item =>
            item is CompetitionModel competition ? competition.DisplayName : string.Empty;
        CompetitionComboBox.SelectionChanged += OnComboBoxSelectionChanged;
        ShotDatePicker.SelectedDateChanged += OnDateChanged;
        TimeField.PropertyChanged += OnTimeFieldPropertyChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal bool IsValid =>
        ShooterComboBox.SelectedItem is ShooterModel
        && CompetitionComboBox.SelectedItem is CompetitionModel
        && DiscTypeComboBox.SelectedItem is DisagDiscType
        && IsDateTimeValid
        && (
            SingleShotRadioButton.IsChecked == true
                ? HasShots && GetInvalidShotIndex() < 0
                : HasSeries && GetInvalidSeriesIndex() < 0
        );

    internal string? ValidationMessage
    {
        get
        {
            bool isSingleShot = SingleShotRadioButton.IsChecked == true;
            int invalidIndex = isSingleShot ? GetInvalidShotIndex() : GetInvalidSeriesIndex();

            if (invalidIndex < 0)
            {
                return null;
            }

            string messageKey = isSingleShot ? nameof(Messages.CheckShot) : nameof(Messages.CheckSeries);

            return string.Format(
                CultureInfo.CurrentCulture,
                LocalizationService.Instance[messageKey],
                invalidIndex + 1
            );
        }
    }

    private bool HasSeries => _seriesFields.Any(seriesField => !string.IsNullOrWhiteSpace(seriesField.Text));

    private bool HasShots => _shotFields.Any(shotField => !string.IsNullOrWhiteSpace(shotField.Text));

    private bool IsDateTimeValid => TryGetShotDateTime(out DateTime shotDateTime) && shotDateTime <= DateTime.Now;

    internal List<ShotModel> BuildShots()
    {
        CompetitionModel? competition = CompetitionComboBox.SelectedItem as CompetitionModel;

        ShooterModel? shooter = ShooterComboBox.SelectedItem as ShooterModel;
        string? discType = (DiscTypeComboBox.SelectedItem as DisagDiscType?)?.ToString();
        TryGetShotDateTime(out DateTime shotDateTime);

        List<ShotModel> shots = [];

        if (SingleShotRadioButton.IsChecked == true)
        {
            for (int index = 0; index < _shotFields.Length; index++)
            {
                if (string.IsNullOrWhiteSpace(_shotFields[index].Text))
                {
                    continue;
                }

                double? distance = string.IsNullOrWhiteSpace(_distanceFields[index].Text)
                    ? null
                    : DecimalFieldInputExtension.Parse(_distanceFields[index].Text);

                shots.Add(
                    ManualShotFactory.Create(
                        shooter,
                        discType,
                        shotDateTime,
                        DecimalFieldInputExtension.Parse(_shotFields[index].Text),
                        distance
                    )
                );
            }

            shots.ForEach(shot => shot.Competition = competition);

            return shots;
        }

        foreach (TextBox seriesField in _seriesFields)
        {
            if (!int.TryParse(seriesField.Text, out int seriesTotal))
            {
                continue;
            }

            shots.AddRange(ManualShotFactory.CreateSeries(shooter, discType, shotDateTime, seriesTotal));
        }

        shots.ForEach(shot => shot.Competition = competition);

        return shots;
    }

    internal void SetCompetitionOptions(List<CompetitionModel> competitions)
    {
        CompetitionComboBox.ItemsSource = competitions;
    }

    internal void SetShooterOptions(List<ShooterModel> shooters)
    {
        ShooterComboBox.ItemsSource = shooters;
    }

    private static bool IsShotEntryValid(string? shotText, string? distanceText)
    {
        bool hasDistance = !string.IsNullOrWhiteSpace(distanceText);

        if (string.IsNullOrWhiteSpace(shotText))
        {
            return !hasDistance;
        }

        return DecimalFieldInputExtension.IsValid(shotText, ShotModel.MaxDecValue)
            && (!hasDistance || DecimalFieldInputExtension.IsValid(distanceText, ShotModel.MaxDistance));
    }

    private static void OnDistanceTextInput(object? sender, TextInputEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            DecimalFieldInputExtension.Filter(textBox, e, ShotModel.MaxDistance);
        }
    }

    private static void OnPastingFromClipboard(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
    }

    private static void OnShotTextInput(object? sender, TextInputEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            DecimalFieldInputExtension.Filter(textBox, e, ShotModel.MaxDecValue);
        }
    }

    private int GetInvalidSeriesIndex()
    {
        for (int index = 0; index < _seriesFields.Length; index++)
        {
            string? text = _seriesFields[index].Text;

            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (!int.TryParse(text, out int total) || total < 0 || total > ManualShotFactory.MaxSeriesTotal)
            {
                return index;
            }
        }

        return -1;
    }

    private int GetInvalidShotIndex()
    {
        for (int index = 0; index < _shotFields.Length; index++)
        {
            if (!IsShotEntryValid(_shotFields[index].Text, _distanceFields[index].Text))
            {
                return index;
            }
        }

        return -1;
    }

    private bool TryGetShotDateTime(out DateTime shotDateTime)
    {
        shotDateTime = default;

        if (ShotDatePicker.SelectedDate is not { } date || TimeField.Time is not { } time)
        {
            return false;
        }

        shotDateTime = date.Date + time.ToTimeSpan();
        return true;
    }

    private void OnComboBoxSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnEntryModeChanged(object? sender, RoutedEventArgs e)
    {
        bool isSingleShot = SingleShotRadioButton.IsChecked == true;

        SeriesFieldPanel.IsEnabled = !isSingleShot;
        SingleShotFieldPanel.IsEnabled = isSingleShot;
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFieldTextChanged(object? sender, TextChangedEventArgs e)
    {
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        ShooterComboBox.Focus(NavigationMethod.Tab);
    }

    private void OnTimeFieldPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TimeInputControl.TimeProperty)
        {
            ValidityChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
