using System;
using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class ShotDataMapper
{
    private const double PositionTolerance = 1;

    public static ResultSheetModel? Map(ShooterModel shooter, IEnumerable<ShotModel> shots)
    {
        List<ShotModel> validShots = [.. shots.Where(shot => shot.IsValid).OrderBy(shot => shot.ShotDateTime)];

        if (validShots.Count == 0)
        {
            return null;
        }

        List<ResultSheetSeriesModel> series =
        [
            .. validShots
                .Select((shot, index) => BuildShot(shot, index + 1))
                .Chunk(ResultSheetSeriesModel.Capacity)
                .Select((seriesShots, index) => new ResultSheetSeriesModel(index + 1, seriesShots)),
        ];

        string discType = validShots[0].DiscType ?? string.Empty;

        return new ResultSheetModel(
            validShots[0].ShotDateTime.Date,
            discType,
            series,
            shooter,
            TargetGeometryProvider.Get(discType)
        );
    }

    private static ShotPositionModel? BuildPosition(ShotModel shot)
    {
        if (shot.Source != ShotSourceType.Receiver || shot.Distance is not { } distance)
        {
            return null;
        }

        double measuredDistance = Math.Sqrt(((double)shot.X * shot.X) + ((double)shot.Y * shot.Y));

        return Math.Abs(measuredDistance - distance) > PositionTolerance
            ? null
            : new ShotPositionModel(shot.X / 100d, shot.Y / 100d);
    }

    private static ResultSheetShotModel BuildShot(ShotModel shot, int number)
    {
        bool isManual = shot.Source == ShotSourceType.Manual;
        decimal? distance = !isManual && shot.Distance is { } measured ? Math.Round((decimal)measured, 1) : null;

        return new ResultSheetShotModel(
            number,
            shot.ShotDateTime,
            Math.Round((decimal)shot.DecValue, 1),
            distance,
            isManual,
            BuildPosition(shot)
        );
    }
}
