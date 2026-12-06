using System.Collections.Generic;

namespace Shoootz.Models.ResultSheets.Common;

internal class TargetGeometryModel
{
    public required double BlackAreaRadius { get; init; }

    public double CenterRadius { get; init; }

    public required double MinimumViewRadius { get; init; }

    public required double OverviewPelletRadius { get; init; }

    public required IReadOnlyList<RingLabelModel> RingLabels { get; init; }

    public required double RingLabelSize { get; init; }

    public required IReadOnlyList<double> RingRadii { get; init; }
}
