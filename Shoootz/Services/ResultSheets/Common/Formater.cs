using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shoootz.Common.Services.Localization;
using Shoootz.Extensions;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class Formater
{
    public const string Dash = "–";

    public static string AverageRings(IReadOnlyCollection<ShotModel> shots)
    {
        return shots.Average(shot => shot.Rings).ToString("0.00", CultureInfo.CurrentCulture);
    }

    public static string AverageTenths(IReadOnlyCollection<ShotModel> shots)
    {
        return shots.Average(shot => shot.Tenths).ToString("0.00", CultureInfo.CurrentCulture);
    }

    public static string Date(DateTime date)
    {
        return date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
    }

    public static string Distance(decimal? distance)
    {
        return distance?.ToString("0.0", CultureInfo.CurrentCulture) ?? Dash;
    }

    public static string Duration(TimeSpan duration)
    {
        return $"{(int)duration.TotalMinutes}:{duration.Seconds:00}";
    }

    public static FieldModel Field(string messageKey, string value)
    {
        return new FieldModel { Label = LocalizationService.Instance[messageKey], Value = value };
    }

    public static decimal? FindBestDistance(IEnumerable<ShotModel> shots)
    {
        return shots.Min(shot => shot.Distance);
    }

    public static string Interval(TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
        {
            return Dash;
        }

        return $"+{(int)interval.TotalMinutes}:{interval.Seconds:00}";
    }

    public static string Rings(IEnumerable<ShotModel> shots)
    {
        return shots.Sum(shot => shot.Rings).ToString("0", CultureInfo.CurrentCulture);
    }

    public static string Tenths(decimal tenths)
    {
        return tenths.ToString("0.0", CultureInfo.CurrentCulture);
    }

    public static string Tenths(IEnumerable<ShotModel> shots)
    {
        return Tenths(shots.Sum(shot => shot.Tenths));
    }

    public static string Time(DateTime time)
    {
        return time.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }

    public static string Value(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? Dash : value;
    }

    public static string WeaponType(string? weaponType)
    {
        return EnumConverter.ToWeaponTypeDisplayText(weaponType);
    }
}
