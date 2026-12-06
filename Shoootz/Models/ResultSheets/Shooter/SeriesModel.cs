using System.Collections.Generic;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Models.ResultSheets.Shooter;

internal class SeriesModel
{
    public const int Capacity = 10;

    public required int Number { get; init; }

    public required IReadOnlyList<ShotModel> Shots { get; init; }
}
