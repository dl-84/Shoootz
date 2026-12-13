using Shoootz.Store.Types;

namespace Shoootz.Store;

public class DbConnectionError
{
    public string? Detail { get; init; }

    public required DbConnectionErrorType Type { get; init; }
}
