using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Controls.TimeInput;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.DisagOriginUpdMessage;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;

namespace Shoootz.Views.Data.Shots.Dialogs.ShotAddDialog;

/// <inheritdoc/>
public partial class ShotAddDialogView : UserControl
{
    private const int MaxShotValue = 10;

    private const int MaxSeriesTotal = ShotsPerSeries * MaxShotValue;

    private const int ShotsPerSeries = 10;

    private readonly TextBox[] _distanceFields;

    private readonly TextBox[] _seriesFields;

    private readonly TextBox[] _shotFields;

    private TextBox? _shooterSearchBox;

    private Border? _shooterSearchClearButton;

    private Path? _shooterSearchIcon;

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

            _distanceFields[index].AddHandler(TextInputEvent, OnDecimalFieldTextInput, RoutingStrategies.Tunnel);
            _shotFields[index].AddHandler(TextInputEvent, OnDecimalFieldTextInput, RoutingStrategies.Tunnel);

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
        ShooterComboBox.AddHandler(KeyDownEvent, OnShooterKeyDown, RoutingStrategies.Tunnel);
        ShooterComboBox.DropDownOpened += OnShooterDropDownOpened;
        ShooterComboBox.SelectionChanged += OnComboBoxSelectionChanged;
        ShooterComboBox.TemplateApplied += OnShooterTemplateApplied;
        ShotDatePicker.SelectedDateChanged += OnDateChanged;
        TimeField.PropertyChanged += OnTimeFieldPropertyChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal bool IsValid =>
        ShooterComboBox.SelectedItem is ShooterModel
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
                    : ParseDecimal(_distanceFields[index].Text);

                shots.Add(CreateShot(shooter, discType, shotDateTime, ParseDecimal(_shotFields[index].Text), distance));
            }

            return shots;
        }

        foreach (TextBox seriesField in _seriesFields)
        {
            if (!int.TryParse(seriesField.Text, out int seriesTotal))
            {
                continue;
            }

            shots.AddRange(
                DistributeSeriesTotal(seriesTotal)
                    .Select(shotValue => CreateShot(shooter, discType, shotDateTime, shotValue, null))
            );
        }

        return shots;
    }

    internal void SetShooterOptions(List<ShooterModel> shooters)
    {
        ShooterComboBox.ItemsSource = shooters;
    }

    private static ShotModel CreateShot(
        ShooterModel? shooter,
        string? discType,
        DateTime shotDateTime,
        double decValue,
        double? distance
    )
    {
        return new ShotModel
        {
            Count = 1,
            DecValue = decValue,
            DiscType = discType,
            Distance = distance,
            IsHot = false,
            IsValid = true,
            ShotDateTime = shotDateTime,
            Shooter = shooter,
        };
    }

    private static List<int> DistributeSeriesTotal(int total)
    {
        int fullShots = Math.Min(total / MaxShotValue, ShotsPerSeries);
        int remainder = total - (fullShots * MaxShotValue);
        int remainingSlots = ShotsPerSeries - fullShots;

        List<int> values = Enumerable.Repeat(MaxShotValue, fullShots).ToList();

        for (int i = 0; i < remainingSlots; i++)
        {
            values.Add(i == 0 ? remainder : 0);
        }

        return values;
    }

    private static bool IsShotEntryValid(string? shotText, string? distanceText)
    {
        bool hasDistance = !string.IsNullOrWhiteSpace(distanceText);

        if (string.IsNullOrWhiteSpace(shotText))
        {
            return !hasDistance;
        }

        bool isShotValid =
            TryParseDecimal(shotText, out double decValue) && decValue is >= 0 and <= ShotModel.MaxDecValue;

        bool isDistanceValid = !hasDistance || (TryParseDecimal(distanceText, out double distance) && distance >= 0);

        return isShotValid && isDistanceValid;
    }

    private static bool MatchesSearch(ShooterModel shooter, string filter)
    {
        string fullName = $"{shooter.Lastname} {shooter.Firstname}";

        return filter
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(token => fullName.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private static void OnDecimalFieldTextInput(object? sender, TextInputEventArgs e)
    {
        if (sender is not TextBox textBox || e.Text != ",")
        {
            return;
        }

        string text = textBox.Text ?? string.Empty;
        int selectionStart = Math.Min(Math.Min(textBox.SelectionStart, textBox.SelectionEnd), text.Length);
        int selectionEnd = Math.Min(Math.Max(textBox.SelectionStart, textBox.SelectionEnd), text.Length);

        if (text.Remove(selectionStart, selectionEnd - selectionStart).Contains(','))
        {
            e.Handled = true;
        }
    }

    private static void OnPastingFromClipboard(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
    }

    private static double ParseDecimal(string? text)
    {
        TryParseDecimal(text, out double value);
        return value;
    }

    private static bool TryParseDecimal(string? text, out double value)
    {
        return double.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private void ApplyShooterFilter()
    {
        string filter = _shooterSearchBox?.Text ?? string.Empty;
        int index = 0;

        foreach (object? item in ShooterComboBox.Items)
        {
            if (item is ShooterModel shooter && ShooterComboBox.ContainerFromIndex(index) is { } container)
            {
                container.IsVisible = MatchesSearch(shooter, filter);
            }

            index++;
        }
    }

    private ComboBoxItem? GetFirstVisibleShooterContainer()
    {
        for (int index = 0; index < ShooterComboBox.ItemCount; index++)
        {
            if (ShooterComboBox.ContainerFromIndex(index) is ComboBoxItem { IsVisible: true } container)
            {
                return container;
            }
        }

        return null;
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

            if (!int.TryParse(text, out int total) || total < 0 || total > MaxSeriesTotal)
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

    private void OnShooterDropDownOpened(object? sender, EventArgs e)
    {
        TextBox? searchBox = _shooterSearchBox;

        if (searchBox is null)
        {
            return;
        }

        searchBox.Text = string.Empty;
        ApplyShooterFilter();
        Dispatcher.UIThread.Post(() => searchBox.Focus(), DispatcherPriority.Input);
    }

    private void OnShooterKeyDown(object? sender, KeyEventArgs e)
    {
        if (
            e.Key == Key.Up
            && ShooterComboBox.IsDropDownOpen
            && e.Source is ComboBoxItem item
            && item == GetFirstVisibleShooterContainer()
        )
        {
            _shooterSearchBox?.Focus();
            e.Handled = true;
        }
    }

    private void OnShooterSearchClearPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_shooterSearchBox is null)
        {
            return;
        }

        _shooterSearchBox.Text = string.Empty;
        _shooterSearchBox.Focus();
        e.Handled = true;
    }

    private void OnShooterSearchKeyDown(object? sender, KeyEventArgs e)
    {
        ComboBoxItem? firstVisible = GetFirstVisibleShooterContainer();

        if (e.Key == Key.Down && firstVisible is not null)
        {
            firstVisible.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && firstVisible?.DataContext is ShooterModel shooter)
        {
            ShooterComboBox.SelectedItem = shooter;
            ShooterComboBox.IsDropDownOpen = false;
            e.Handled = true;
        }
    }

    private void OnShooterSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        bool hasText = !string.IsNullOrEmpty(_shooterSearchBox?.Text);

        if (_shooterSearchIcon is not null)
        {
            _shooterSearchIcon.IsVisible = !hasText;
        }

        if (_shooterSearchClearButton is not null)
        {
            _shooterSearchClearButton.IsVisible = hasText;
        }

        ApplyShooterFilter();
    }

    private void OnShooterTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        _shooterSearchBox = e.NameScope.Find<TextBox>("ShooterSearchBox");
        _shooterSearchClearButton = e.NameScope.Find<Border>("ShooterSearchClearButton");
        _shooterSearchIcon = e.NameScope.Find<Path>("ShooterSearchIcon");

        if (_shooterSearchBox is not null)
        {
            _shooterSearchBox.KeyDown += OnShooterSearchKeyDown;
            _shooterSearchBox.TextChanged += OnShooterSearchTextChanged;
        }

        if (_shooterSearchClearButton is not null)
        {
            _shooterSearchClearButton.PointerPressed += OnShooterSearchClearPressed;
        }
    }

    private void OnTimeFieldPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TimeInputControl.TimeProperty)
        {
            ValidityChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
