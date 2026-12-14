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

namespace Shoootz.Views.Data.Shots.Dialogs.ShotDialog;

/// <inheritdoc/>
public partial class ShotDialogView : UserControl
{
    private readonly TextBox[] _distanceFields;

    private readonly TextBox[] _seriesFields;

    private readonly TextBox[] _shotFields;

    private List<ShotModel> _editedShots = [];

    public ShotDialogView()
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

        EditDistanceField.AddHandler(TextInputEvent, OnDistanceTextInput, RoutingStrategies.Tunnel);
        EditShotField.AddHandler(TextInputEvent, OnShotTextInput, RoutingStrategies.Tunnel);
        EditDistanceField.TextChanged += OnFieldTextChanged;
        EditShotField.TextChanged += OnFieldTextChanged;

        TextBox[] editFields = [EditDistanceField, EditShotField];

        foreach (TextBox entryField in _distanceFields.Concat(editFields).Concat(_seriesFields).Concat(_shotFields))
        {
            entryField.ContextFlyout = null;
            entryField.AddHandler(TextBox.PastingFromClipboardEvent, OnPastingFromClipboard);
        }

        WeaponTypeComboBox.ItemsSource = new[]
        {
            DisagDiscType.LG,
            DisagDiscType.LP,
            DisagDiscType.LGA,
            DisagDiscType.LPA,
        };
        WeaponTypeComboBox.SelectedItem = DisagDiscType.LG;
        TimeField.Time = TimeOnly.FromDateTime(DateTime.Now);

        Loaded += OnLoaded;
        WeaponTypeComboBox.SelectionChanged += OnComboBoxSelectionChanged;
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

    internal bool IsValid => _editedShots.Count > 0 ? IsEditValid : IsAddValid;

    internal string? ValidationMessage
    {
        get
        {
            if (_editedShots.Count > 0)
            {
                return EditValidationMessage;
            }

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

    private string? EditValidationMessage
    {
        get
        {
            if (!IsSingleEdit)
            {
                return null;
            }

            if (!DecimalFieldInputExtension.IsValid(EditShotField.Text, ShotModel.MaxDecValue))
            {
                return LocalizationService.Instance[nameof(Messages.ShotValueInvalidMessage)];
            }

            return IsEditedDistanceValid ? null : LocalizationService.Instance[nameof(Messages.DistanceInvalidMessage)];
        }
    }

    private bool HasSeries => _seriesFields.Any(seriesField => !string.IsNullOrWhiteSpace(seriesField.Text));

    private bool HasShots => _shotFields.Any(shotField => !string.IsNullOrWhiteSpace(shotField.Text));

    private bool IsAddValid =>
        ShooterComboBox.SelectedItem is ShooterModel
        && CompetitionComboBox.SelectedItem is CompetitionModel
        && WeaponTypeComboBox.SelectedItem is DisagDiscType
        && IsDateTimeValid
        && (
            SingleShotRadioButton.IsChecked == true
                ? HasShots && GetInvalidShotIndex() < 0
                : HasSeries && GetInvalidSeriesIndex() < 0
        );

    private bool IsDateTimeValid => TryGetShotDateTime(out DateTime shotDateTime) && shotDateTime <= DateTime.Now;

    private bool IsEditedDistanceValid =>
        (_editedShots[0].Source == ShotSourceType.Manual && string.IsNullOrWhiteSpace(EditDistanceField.Text))
        || DecimalFieldInputExtension.IsValid(EditDistanceField.Text, ShotModel.MaxDistance);

    private bool IsEditValid
    {
        get
        {
            if (_editedShots.Any(shot => BuildDateTime(shot) > DateTime.Now))
            {
                return false;
            }

            if (!IsSingleEdit)
            {
                return true;
            }

            return (ShooterComboBox.SelectedItem is ShooterModel || _editedShots[0].Shooter is null)
                && CompetitionComboBox.SelectedItem is CompetitionModel
                && ShotDatePicker.SelectedDate is not null
                && TimeField.Time is not null
                && DecimalFieldInputExtension.IsValid(EditShotField.Text, ShotModel.MaxDecValue)
                && IsEditedDistanceValid;
        }
    }

    private bool IsSingleEdit => _editedShots.Count == 1;

    internal List<ShotModel> BuildChangedShots()
    {
        List<ShotModel> changedShots = [];

        foreach (ShotModel shot in _editedShots)
        {
            ShotModel changed = new()
            {
                Competition = CompetitionComboBox.SelectedItem as CompetitionModel ?? shot.Competition,
                DecValue = IsSingleEdit ? ReadValue(EditShotField.Text, shot.DecValue) ?? shot.DecValue : shot.DecValue,
                Distance = IsSingleEdit ? ReadValue(EditDistanceField.Text, shot.Distance) : shot.Distance,
                Id = shot.Id,
                ShotDateTime = BuildDateTime(shot),
                Shooter = ShooterComboBox.SelectedItem as ShooterModel ?? shot.Shooter,
                WeaponType = (WeaponTypeComboBox.SelectedItem as DisagDiscType?)?.ToString() ?? shot.WeaponType,
            };

            if (
                changed.Competition?.Competition != shot.Competition?.Competition
                || changed.Competition?.Discipline != shot.Competition?.Discipline
                || !changed.DecValue.Equals(shot.DecValue)
                || !Nullable.Equals(changed.Distance, shot.Distance)
                || changed.ShotDateTime != shot.ShotDateTime
                || changed.Shooter?.Id != shot.Shooter?.Id
                || changed.WeaponType != shot.WeaponType
            )
            {
                changedShots.Add(changed);
            }
        }

        return changedShots;
    }

    internal List<ShotModel> BuildShots()
    {
        CompetitionModel? competition = CompetitionComboBox.SelectedItem as CompetitionModel;

        ShooterModel? shooter = ShooterComboBox.SelectedItem as ShooterModel;
        string? weaponType = (WeaponTypeComboBox.SelectedItem as DisagDiscType?)?.ToString();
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
                        weaponType,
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

            shots.AddRange(ManualShotFactory.CreateSeries(shooter, weaponType, shotDateTime, seriesTotal));
        }

        shots.ForEach(shot => shot.Competition = competition);

        return shots;
    }

    internal void LoadShots(List<ShotModel> shots)
    {
        _editedShots = shots;
        ShotModel first = shots[0];

        ShooterComboBox.SelectedItem = shots.All(shot => shot.Shooter?.Id == first.Shooter?.Id)
            ? ShooterComboBox.Items.OfType<ShooterModel>().FirstOrDefault(shooter => shooter.Id == first.Shooter?.Id)
            : null;
        CompetitionComboBox.SelectedItem = shots.All(shot =>
            shot.Competition?.DisplayName == first.Competition?.DisplayName
        )
            ? CompetitionComboBox
                .Items.OfType<CompetitionModel>()
                .FirstOrDefault(competition =>
                    competition.Competition == first.Competition?.Competition
                    && competition.Discipline == first.Competition?.Discipline
                )
            : null;
        WeaponTypeComboBox.SelectedItem =
            shots.All(shot => shot.WeaponType == first.WeaponType)
            && Enum.TryParse(first.WeaponType, out DisagDiscType weaponType)
                ? weaponType
                : null;
        ShotDatePicker.SelectedDate = shots.All(shot => shot.ShotDateTime.Date == first.ShotDateTime.Date)
            ? first.ShotDateTime.Date
            : null;

        SeriesDivider.IsVisible = false;
        SeriesRow.IsVisible = false;

        SingleShotDivider.IsVisible = false;
        SingleShotRow.IsVisible = false;

        TimeField.IsEnabled = IsSingleEdit;
        TimeField.Time = shots.All(shot =>
            shot.ShotDateTime.Hour == first.ShotDateTime.Hour && shot.ShotDateTime.Minute == first.ShotDateTime.Minute
        )
            ? new TimeOnly(first.ShotDateTime.Hour, first.ShotDateTime.Minute)
            : null;

        if (!IsSingleEdit)
        {
            return;
        }

        EditShotPanel.IsVisible = true;
        EditShotField.Text = DecimalFieldInputExtension.Format(first.DecValue);
        EditDistanceField.Text = first.Distance is { } distance ? DecimalFieldInputExtension.Format(distance) : null;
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

    private static double? ReadValue(string? text, double? original)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        bool isUntouched = original is { } value && text == DecimalFieldInputExtension.Format(value);

        return isUntouched ? original : DecimalFieldInputExtension.Parse(text);
    }

    private DateTime BuildDateTime(ShotModel shot)
    {
        if (ShotDatePicker.SelectedDate is not { } date)
        {
            return shot.ShotDateTime;
        }

        DateTime original = shot.ShotDateTime;
        TimeSpan time = original.TimeOfDay;

        if (IsSingleEdit && TimeField.Time is { } entered)
        {
            if (entered.Hour != original.Hour || entered.Minute != original.Minute)
            {
                time = new TimeSpan(0, entered.Hour, entered.Minute, original.Second, original.Millisecond);
            }
        }

        return DateTime.SpecifyKind(date.Date + time, original.Kind);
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
        if (_editedShots.Count == 0)
        {
            ShotDatePicker.SelectedDate ??= DateTime.Today;
        }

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
