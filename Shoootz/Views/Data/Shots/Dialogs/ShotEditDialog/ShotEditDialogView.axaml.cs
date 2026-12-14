using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Shot;
using Shoootz.Views.Extensions;

namespace Shoootz.Views.Data.Shots.Dialogs.ShotEditDialog;

/// <inheritdoc/>
public partial class ShotEditDialogView : UserControl
{
    private const string ErrorClass = "error";

    private bool _isEmptyDistanceAllowed;

    public ShotEditDialogView()
    {
        InitializeComponent();
        DecValueField.AddHandler(TextInputEvent, OnDecValueTextInput, RoutingStrategies.Tunnel);
        DecValueField.TextChanged += OnFieldTextChanged;
        DistanceField.AddHandler(TextInputEvent, OnDistanceTextInput, RoutingStrategies.Tunnel);
        DistanceField.TextChanged += OnFieldTextChanged;
    }

    internal event EventHandler? ValidityChanged;

    internal string? ErrorMessage { get; private set; }

    internal void ApplyTo(ShotModel shot)
    {
        shot.Competition = CompetitionComboBox.SelectedItem as CompetitionModel;
        shot.DecValue = DecimalFieldInputExtension.Parse(DecValueField.Text);
        shot.Distance = string.IsNullOrWhiteSpace(DistanceField.Text)
            ? null
            : DecimalFieldInputExtension.Parse(DistanceField.Text);
    }

    internal void LoadShot(ShotModel shot, List<CompetitionModel> competitions)
    {
        CompetitionComboBox.SearchTextSelector = item =>
            item is CompetitionModel competition ? competition.DisplayName : string.Empty;

        CompetitionComboBox.ItemsSource = competitions;

        CompetitionComboBox.SelectedItem = competitions.Find(competition =>
            competition.Competition == shot.Competition?.Competition
            && competition.Discipline == shot.Competition?.Discipline
        );

        _isEmptyDistanceAllowed = shot.Source == ShotSourceType.Manual;
        DecValueField.Text = DecimalFieldInputExtension.Format(shot.DecValue);
        DistanceField.Text = shot.Distance is { } distance ? DecimalFieldInputExtension.Format(distance) : null;
    }

    internal bool Validate()
    {
        bool isDecValueValid = DecimalFieldInputExtension.IsValid(DecValueField.Text, ShotModel.MaxDecValue);

        bool isDistanceValid =
            (_isEmptyDistanceAllowed && string.IsNullOrWhiteSpace(DistanceField.Text))
            || DecimalFieldInputExtension.IsValid(DistanceField.Text, ShotModel.MaxDistance);

        DecValueField.Classes.Set(ErrorClass, !isDecValueValid);
        DistanceField.Classes.Set(ErrorClass, !isDistanceValid);

        string? messageKey = null;

        if (!isDecValueValid)
        {
            messageKey = nameof(Messages.ShotValueInvalidMessage);
        }
        else if (!isDistanceValid)
        {
            messageKey = nameof(Messages.DistanceInvalidMessage);
        }

        ErrorMessage = messageKey is null ? null : LocalizationService.Instance[messageKey];

        return isDecValueValid && isDistanceValid;
    }

    private void OnDecValueTextInput(object? sender, TextInputEventArgs e)
    {
        DecimalFieldInputExtension.Filter(DecValueField, e, ShotModel.MaxDecValue);
    }

    private void OnDistanceTextInput(object? sender, TextInputEventArgs e)
    {
        DecimalFieldInputExtension.Filter(DistanceField, e, ShotModel.MaxDistance);
    }

    private void OnFieldTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            textBox.Classes.Set(ErrorClass, false);
        }

        ErrorMessage = null;
        ValidityChanged?.Invoke(this, EventArgs.Empty);
    }
}
