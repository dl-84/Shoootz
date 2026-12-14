using System;
using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.Shooter;

namespace Shoootz.Models.ResultSheets.Shooter;

internal class SheetModel
{
    public required DateTime Date { get; init; }

    public string? Competition { get; init; }

    public required IReadOnlyList<SeriesModel> Series { get; init; }

    public required ShooterModel Shooter { get; init; }

    public IReadOnlyList<ShotModel> Shots => Series.SelectMany(series => series.Shots).ToList();

    public TargetGeometryModel? TargetGeometry { get; init; }

    public required string WeaponType { get; init; }
}
