using System;
using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;

namespace Shoootz.Services.ManualShots;

internal static class ManualShotFactory
{
    public const int MaxSeriesTotal = SeriesModel.Capacity * MaxShotValue;

    private const int MaxShotValue = 10;

    public static ShotModel Create(
        ShooterModel? shooter,
        string? weaponType,
        DateTime shotDateTime,
        double decValue,
        double? distance
    )
    {
        return new ShotModel
        {
            Count = 1,
            DecValue = decValue,
            Distance = distance,
            IsHot = false,
            IsValid = true,
            ShotDateTime = shotDateTime,
            Shooter = shooter,
            WeaponType = weaponType,
        };
    }

    public static IEnumerable<ShotModel> CreateSeries(
        ShooterModel? shooter,
        string? weaponType,
        DateTime shotDateTime,
        int seriesTotal
    )
    {
        return DistributeSeriesTotal(seriesTotal)
            .Select(shotValue => Create(shooter, weaponType, shotDateTime, shotValue, null));
    }

    private static List<int> DistributeSeriesTotal(int total)
    {
        int fullShots = Math.Min(total / MaxShotValue, SeriesModel.Capacity);
        int remainder = total - (fullShots * MaxShotValue);
        int remainingSlots = SeriesModel.Capacity - fullShots;

        List<int> values = [.. Enumerable.Repeat(MaxShotValue, fullShots)];

        for (int i = 0; i < remainingSlots; i++)
        {
            values.Add(i == 0 ? remainder : 0);
        }

        return values;
    }
}
