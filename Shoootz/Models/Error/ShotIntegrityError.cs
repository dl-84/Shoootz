namespace Shoootz.Models.Error;

internal class ShotIntegrityError
{
    public required ShotIntegrityErrorType ErrorType { get; init; }

    public required int ShotId { get; init; }
}
