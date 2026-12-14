using System;
using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets.Common;
using ShotModel = Shoootz.Models.ResultSheets.Common.ShotModel;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class ShotDataMapper
{
    private const double PositionTolerance = 1;

    public static List<SheetModel> Map(ShooterModel shooter, IEnumerable<Models.Shot.ShotModel> shots)
    {
        return
        [
            .. shots
                .Where(shot => shot.IsValid)
                .OrderBy(shot => shot.ShotDateTime)
                .GroupBy(shot => (shot.ShotDateTime.Date, shot.WeaponType, shot.Competition?.DisplayName))
                .Select(group => BuildSheet(shooter, [.. group])),
        ];
    }

    internal static ShotModel BuildShot(Models.Shot.ShotModel shot, int number, TargetGeometryModel? geometry)
    {
        decimal? distance =
            shot.Source == ShotSourceType.Receiver && shot.Distance is { } measured
                ? Math.Round((decimal)measured, 1)
                : null;
        decimal tenths = Math.Round((decimal)shot.DecValue, 1);

        return new ShotModel
        {
            Distance = distance,
            IsInnerTen = IsInnerTen(tenths, distance, geometry),
            IsManual = shot.IsManual,
            Number = number,
            Position = BuildPosition(shot),
            Tenths = tenths,
            Time = shot.ShotDateTime,
        };
    }

    private static ShotPositionModel? BuildPosition(Models.Shot.ShotModel shot)
    {
        if (shot.Source != ShotSourceType.Receiver || shot.Distance is not { } distance)
        {
            return null;
        }

        double measuredDistance = Math.Sqrt(((double)shot.X * shot.X) + ((double)shot.Y * shot.Y));

        return Math.Abs(measuredDistance - distance) > PositionTolerance
            ? null
            : new ShotPositionModel { HorizontalMillimeters = shot.X / 100d, VerticalMillimeters = shot.Y / 100d };
    }

    private static SheetModel BuildSheet(ShooterModel shooter, List<Models.Shot.ShotModel> validShots)
    {
        string weaponType = validShots[0].WeaponType ?? string.Empty;
        TargetGeometryModel? geometry = TargetGeometryProvider.Get(weaponType);

        List<SeriesModel> series =
        [
            .. validShots
                .Select((shot, index) => BuildShot(shot, index + 1, geometry))
                .Chunk(SeriesModel.Capacity)
                .Select((seriesShots, index) => new SeriesModel { Number = index + 1, Shots = seriesShots }),
        ];

        return new SheetModel
        {
            Date = validShots[0].ShotDateTime.Date,
            Competition = validShots[0].Competition?.DisplayName,
            Series = series,
            Shooter = shooter,
            TargetGeometry = geometry,
            WeaponType = weaponType,
        };
    }

    private static bool IsInnerTen(decimal tenths, decimal? distance, TargetGeometryModel? geometry)
    {
        if (geometry is null)
        {
            return false;
        }

        return distance is { } measured
            ? measured <= (decimal)geometry.InnerTenMinimumDistance * 100
            : tenths >= geometry.InnerTenMinimumTenths;
    }
}
