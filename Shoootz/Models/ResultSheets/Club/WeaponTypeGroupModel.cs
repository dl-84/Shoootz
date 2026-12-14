using System.Collections.Generic;

namespace Shoootz.Models.ResultSheets.Club;

internal class WeaponTypeGroupModel
{
    public required IReadOnlyList<RankedShooterModel> Shooters { get; init; }

    public required string WeaponType { get; init; }
}
