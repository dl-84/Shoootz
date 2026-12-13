using System.Collections.Generic;
using Shoootz.Models.Error;

namespace Shoootz.Models.Shot;

internal class VerifiedShotsModel
{
    public required List<ShotIntegrityError> Issues { get; init; }

    public required List<ShotModel> Shots { get; init; }
}
