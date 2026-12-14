using System;
using System.Collections.Generic;

namespace Shoootz.Models.ResultSheets.Club;

internal class ClubSheetModel
{
    public required string ClubName { get; init; }

    public string? Competition { get; init; }

    public required DateTime Date { get; init; }

    public required IReadOnlyList<WeaponTypeGroupModel> Groups { get; init; }

    public required int ShooterCount { get; init; }
}
