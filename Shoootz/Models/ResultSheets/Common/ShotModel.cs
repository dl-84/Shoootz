using System;

namespace Shoootz.Models.ResultSheets.Common;

internal class ShotModel
{
    public decimal? Distance { get; init; }

    public bool IsInnerTen { get; init; }

    public bool IsManual { get; init; }

    public required int Number { get; init; }

    public ShotPositionModel? Position { get; init; }

    public int Rings => (int)Math.Floor(Tenths);

    public required decimal Tenths { get; init; }

    public required DateTime Time { get; init; }
}
