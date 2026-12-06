using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class Formater
{
    private const string Dash = "–";

    public static string AverageRings(IReadOnlyCollection<ResultSheetShotModel> shots)
    {
        return shots.Average(shot => shot.Rings).ToString("0.00", CultureInfo.CurrentCulture);
    }

    public static string AverageTenths(IReadOnlyCollection<ResultSheetShotModel> shots)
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

    public static decimal? FindBestDistance(IEnumerable<ResultSheetShotModel> shots)
    {
        return shots.Min(shot => shot.Distance);
    }

    public static string Rings(IEnumerable<ResultSheetShotModel> shots)
    {
        return shots.Sum(shot => shot.Rings).ToString("0", CultureInfo.CurrentCulture);
    }

    public static string Tenths(decimal tenths)
    {
        return tenths.ToString("0.0", CultureInfo.CurrentCulture);
    }

    public static string Tenths(IEnumerable<ResultSheetShotModel> shots)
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
}
