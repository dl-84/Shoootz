using System.Threading.Tasks;
using Result;
using Result.Types;
using Shoootz.Store.Types;

namespace Shoootz.Store.Services;

public interface IConnectionTester
{
    Task<Result<Unit, DbConnectionError>> Run(ProviderType provider, string connectionString);
}
