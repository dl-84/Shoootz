using System;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class TargetGeometryProvider
{
    private static readonly TargetGeometryModel _airPistol = new()
    {
        BlackAreaRadius = 29.75,
        MinimumViewRadius = 30.5,
        OverviewPelletRadius = 1.35,
        RingLabels = [new RingLabelModel { Radius = 25.75, Ring = 7 }, new RingLabelModel { Radius = 17.75, Ring = 8 }],
        RingLabelSize = 3.2,
        RingRadii = [77.75, 69.75, 61.75, 53.75, 45.75, 37.75, 29.75, 21.75, 13.75, 5.75],
    };

    private static readonly TargetGeometryModel _airRifle = new()
    {
        BlackAreaRadius = 15.25,
        CenterRadius = 0.25,
        MinimumViewRadius = 8.5,
        OverviewPelletRadius = 0.42,
        RingLabels = [new RingLabelModel { Radius = 6.5, Ring = 7 }, new RingLabelModel { Radius = 4, Ring = 8 }],
        RingLabelSize = 1,
        RingRadii = [22.75, 20.25, 17.75, 15.25, 12.75, 10.25, 7.75, 5.25, 2.75],
    };

    public static TargetGeometryModel? Get(string? discType)
    {
        return discType?.ToUpperInvariant() switch
        {
            "LG" or "LGA" => _airRifle,
            "LP" or "LPA" => _airPistol,
            _ => null,
        };
    }
}
