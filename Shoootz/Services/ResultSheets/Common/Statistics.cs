using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class Statistics
{
    private const double PelletDiameter = 4.5;

    public static ShotPositionModel? GroupCenter(IReadOnlyCollection<ShotModel> shots)
    {
        List<ShotPositionModel> positions = GetPositions(shots);

        if (positions.Count == 0)
        {
            return null;
        }

        return new ShotPositionModel
        {
            HorizontalMillimeters = positions.Average(position => position.HorizontalMillimeters),
            VerticalMillimeters = positions.Average(position => position.VerticalMillimeters),
        };
    }

    public static double? GroupDiameter(IReadOnlyCollection<ShotModel> shots)
    {
        List<ShotPositionModel> positions = GetPositions(shots);

        return positions.Count == 0 ? null : (EnclosingCircle.Smallest(positions).Radius * 2) + PelletDiameter;
    }

    public static int InnerTens(IEnumerable<ShotModel> shots)
    {
        return shots.Count(shot => shot.IsInnerTen);
    }

    private static List<ShotPositionModel> GetPositions(IReadOnlyCollection<ShotModel> shots)
    {
        return [.. shots.Select(shot => shot.Position).OfType<ShotPositionModel>()];
    }
}
