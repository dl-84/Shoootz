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
                .GroupBy(shot => (shot.ShotDateTime.Date, shot.DiscType, shot.ShotInfo?.MenuPointName))
                .Select(group => BuildSheet(shooter, [.. group])),
        ];
    }

    private static SheetModel BuildSheet(ShooterModel shooter, List<Models.Shot.ShotModel> validShots)
    {
        List<SeriesModel> series =
        [
            .. validShots
                .Select((shot, index) => BuildShot(shot, index + 1))
                .Chunk(SeriesModel.Capacity)
                .Select((seriesShots, index) => new SeriesModel { Number = index + 1, Shots = seriesShots }),
        ];

        string discType = validShots[0].DiscType ?? string.Empty;

        return new SheetModel
        {
            Date = validShots[0].ShotDateTime.Date,
            DiscType = discType,
            Discipline = validShots[0].ShotInfo?.MenuPointName,
            Series = series,
            Shooter = shooter,
            TargetGeometry = TargetGeometryProvider.Get(discType),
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

    private static ShotModel BuildShot(Models.Shot.ShotModel shot, int number)
    {
        bool isManual = shot.Source == ShotSourceType.Manual;
        decimal? distance = !isManual && shot.Distance is { } measured ? Math.Round((decimal)measured, 1) : null;

        return new ShotModel
        {
            Distance = distance,
            IsManual = isManual,
            Number = number,
            Position = BuildPosition(shot),
            Tenths = Math.Round((decimal)shot.DecValue, 1),
            Time = shot.ShotDateTime,
        };
    }
}
