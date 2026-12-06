using System.Collections.Generic;

namespace Shoootz.Models.ResultSheets.Common;

internal record TargetGeometryModel(
    double BlackAreaRadius,
    double CenterRadius,
    double MinimumViewRadius,
    double OverviewPelletRadius,
    double RingLabelSize,
    IReadOnlyList<RingLabelModel> RingLabels,
    IReadOnlyList<double> RingRadii
);
