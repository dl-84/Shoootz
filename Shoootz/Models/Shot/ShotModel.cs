using System;
using System.Globalization;
using Shoootz.Models.Shooter;

namespace Shoootz.Models.Shot;

internal class ShotModel
{
    public const double MaxDecValue = 10.9;

    public const double MaxDistance = 9999.9;

    private const string DateFormat = "dd.MM.yyyy";

    private const string DecValueFormat = "0.0";

    private const string TimeFormat = "HH:mm:ss";

    public CompetitionModel? Competition { get; set; }

    public int Count { get; set; }

    public double DecValue { get; set; }

    public string DecValueText => DecValue.ToString(DecValueFormat, CultureInfo.CurrentCulture);

    public double? Distance { get; set; }

    public string DistanceText => Distance is { } distance ? $"{distance:0.0}" : "–";

    public int Id { get; set; }

    public bool IsEdited { get; set; }

    public bool IsHot { get; set; }

    public bool IsManual => Source == ShotSourceType.Manual || IsEdited;

    public bool IsValid { get; set; }

    public DateTime ShotDateTime { get; set; }

    public string ShotDateText => ShotDateTime.ToString(DateFormat, CultureInfo.CurrentCulture);

    public string ShotDateTimeText => $"{ShotDateText} {ShotTimeText}";

    public ShooterModel? Shooter { get; set; }

    public string ShotTimeText => ShotDateTime.ToString(TimeFormat, CultureInfo.CurrentCulture);

    public ShotSourceType Source { get; set; }

    public string? WeaponType { get; set; }

    public int X { get; set; }

    public int Y { get; set; }
}
