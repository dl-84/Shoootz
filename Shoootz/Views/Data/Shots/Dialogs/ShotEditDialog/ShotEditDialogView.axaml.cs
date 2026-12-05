using System.Globalization;
using Avalonia.Controls;
using Shoootz.Common.Resources.Lang;
using Shoootz.Models.Shot;
using Shoootz.Views.Extensions;

namespace Shoootz.Views.Data.Shots.Dialogs.ShotEditDialog;

/// <inheritdoc/>
public partial class ShotEditDialogView : UserControl
{
    private bool _isEmptyDistanceAllowed;

    public ShotEditDialogView()
    {
        InitializeComponent();
    }

    internal void ApplyTo(ShotModel shot)
    {
        shot.DecValue = ParseDecimal(DecValueField.Text);
        shot.Distance = string.IsNullOrWhiteSpace(DistanceField.Text) ? null : ParseDecimal(DistanceField.Text);
    }

    internal void LoadShot(ShotModel shot)
    {
        _isEmptyDistanceAllowed = shot.Source == ShotSourceType.Manual;
        DecValueField.Text = shot.DecValue.ToString("0.0", CultureInfo.CurrentCulture);
        DistanceField.Text = shot.Distance?.ToString("0.0", CultureInfo.CurrentCulture);
    }

    internal bool Validate()
    {
        bool isDecValueValid = DecValueField.SetError(
            TryParseDecimal(DecValueField.Text, out double decValue)
                && decValue >= 0
                && decValue <= ShotModel.MaxDecValue,
            nameof(Messages.ShotValueInvalidMessage)
        );

        bool isDistanceValid = DistanceField.SetError(
            (_isEmptyDistanceAllowed && string.IsNullOrWhiteSpace(DistanceField.Text))
                || (
                    TryParseDecimal(DistanceField.Text, out double distance)
                    && distance >= 0
                    && double.IsFinite(distance)
                ),
            nameof(Messages.DistanceInvalidMessage)
        );

        return isDecValueValid && isDistanceValid;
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
}
