using System;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class TargetGeometryProvider
{
    private static readonly TargetGeometryModel _airPistol = new()
    {
        BlackAreaRadius = 29.75,
        CircleRadii = [77.75, 69.75, 61.75, 53.75, 45.75, 37.75, 29.75, 21.75, 13.75, 5.75, 2.5],
        InnerTenMinimumDistance = 4.75,
        InnerTenMinimumTenths = 10.4m,
        MinimumViewRadius = 30.5,
        RingLabels = [new RingLabelModel { Radius = 25.75, Ring = 7 }, new RingLabelModel { Radius = 17.75, Ring = 8 }],
        RingLabelSize = 3.2,
    };

    private static readonly TargetGeometryModel _airRifle = new()
    {
        BlackAreaRadius = 15.25,
        CenterRadius = 0.25,
        CircleRadii = [22.75, 20.25, 17.75, 15.25, 12.75, 10.25, 7.75, 5.25, 2.75],
        InnerTenMinimumDistance = 2.0,
        InnerTenMinimumTenths = 10.2m,
        MinimumViewRadius = 12.5,
        RingLabels = [new RingLabelModel { Radius = 6.5, Ring = 7 }, new RingLabelModel { Radius = 4, Ring = 8 }],
        RingLabelSize = 1.7,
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
