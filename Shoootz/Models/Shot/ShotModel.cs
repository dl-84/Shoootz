using System;
using System.Globalization;
using Shoootz.Models.Shooter;

namespace Shoootz.Models.Shot;

internal class ShotModel
{
    public const double MaxDecValue = 10.9;

    public const double MaxDistance = 9999.9;

    private const string DateTimeFormat = "dd.MM.yyyy HH:mm:ss";

    private const string DecValueFormat = "0.0";

    public CompetitionModel? Competition { get; set; }

    public int Count { get; set; }

    public double DecValue { get; set; }

    public string DecValueText => DecValue.ToString(DecValueFormat, CultureInfo.CurrentCulture);

    public string? DiscType { get; set; }

    public double? Distance { get; set; }

    public string DistanceText => Distance is { } distance ? $"{distance:0.0}" : "–";

    public int Id { get; set; }

    public bool IsEdited { get; set; }

    public bool IsHot { get; set; }

    public bool IsValid { get; set; }

    public DateTime ShotDateTime { get; set; }

    public string ShotDateTimeText => ShotDateTime.ToString(DateTimeFormat, CultureInfo.CurrentCulture);

    public ShooterModel? Shooter { get; set; }

    public ShotSourceType Source { get; set; }

    public int X { get; set; }

    public int Y { get; set; }
}
