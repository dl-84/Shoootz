using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;

namespace Shoootz.Models.ResultSheets.Club;

internal class RankedShooterModel
{
    public decimal? BestDistance => Shots.Min(shot => shot.Distance);

    public required string Name { get; init; }

    public required IReadOnlyList<SeriesModel> Series { get; init; }

    public IReadOnlyList<ShotModel> Shots => [.. Series.SelectMany(series => series.Shots)];
}
