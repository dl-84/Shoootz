using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Result;
using Result.Types;
using Shoootz.Models.Club;
using Shoootz.Models.Database;
using Shoootz.Models.Error;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;

namespace Shoootz.Services.Store;

internal interface IStoreService
{
    event EventHandler? ConnectionChanged;

    string DbVersion { get; }

    bool IsConnected { get; }

    Task<Result<Unit, StoreSaveErrorModel>> AssignClubAsync(IReadOnlyCollection<string> shooterIds, string clubName);

    void Connect();

    void Disconnect();

    Task<Result<Unit, StoreSaveErrorModel>> DeleteClubsAsync(IReadOnlyCollection<int> ids);

    Task<Result<Unit, StoreSaveErrorModel>> DeleteDatabaseAsync();

    Task<Result<Unit, StoreSaveErrorModel>> DeleteShootersAsync(IReadOnlyCollection<string> ids, bool deleteShots);

    Task<Result<Unit, StoreSaveErrorModel>> DeleteShotsAsync(IReadOnlyCollection<int> ids);

    Task<Result<Unit, StoreSaveErrorModel>> EditShotsAsync(IReadOnlyCollection<ShotModel> shots);

    Task<Result<List<ClubModel>, StoreReadErrorModel>> GetClubsAsync();

    Task<Result<List<CompetitionModel>, StoreReadErrorModel>> GetCompetitionsAsync();

    Task<DbStatusType> GetDbStatusAsync();

    Task<Result<List<ShooterModel>, StoreReadErrorModel>> GetShootersAsync();

    Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsAsync();

    Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsForClubAsync(int clubId);

    Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsForShooterAsync(string shooterId);

    Task<Result<VerifiedShotsModel, StoreReadErrorModel>> GetVerifiedShotsAsync();

    Task<string?> InitializeAndConnectAsync();

    Task<Result<Unit, StoreSaveErrorModel>> SaveClubAsync(ClubModel club);

    Task<Result<Unit, StoreSaveErrorModel>> SaveManualShotsAsync(IReadOnlyCollection<ShotModel> shots);

    Task<Result<Unit, StoreSaveErrorModel>> SaveShooterAsync(ShooterModel shooter, bool isNew);

    Task<Result<Unit, StoreSaveErrorModel>> SaveShotAsync(ShotModel shot);
}
