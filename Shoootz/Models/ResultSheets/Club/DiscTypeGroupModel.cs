using System.Collections.Generic;

namespace Shoootz.Models.ResultSheets.Club;

internal class DiscTypeGroupModel
{
    public required string DiscType { get; init; }

    public required IReadOnlyList<RankedShooterModel> Shooters { get; init; }
}
