using System;
using Shoootz.Models.Shooter;

namespace Shoootz.Models.Shot;

internal class ShotModel
{
    public const double MaxDecValue = 10.9;

    public const double MaxDistance = 9999.9;

    public CompetitionModel? Competition { get; set; }

    public int Count { get; set; }

    public double DecValue { get; set; }

    public string? DiscType { get; set; }

    public double? Distance { get; set; }

    public string DistanceText => Distance is { } distance ? $"{distance:0.0}" : "–";

    public int Id { get; set; }

    public bool IsEdited { get; set; }

    public bool IsHot { get; set; }

    public bool IsValid { get; set; }

    public DateTime ShotDateTime { get; set; }

    public ShooterModel? Shooter { get; set; }

    public ShotSourceType Source { get; set; }

    public int X { get; set; }

    public int Y { get; set; }
}
