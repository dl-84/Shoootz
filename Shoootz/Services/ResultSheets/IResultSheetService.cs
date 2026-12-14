using System.Collections.Generic;
using System.Threading.Tasks;
using Shoootz.Models.ResultSheets;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;

namespace Shoootz.Services.ResultSheets;

internal interface IResultSheetService
{
    Task<ResultSheetDocumentModel?> CreateClubResultSheetAsync(string clubName, IEnumerable<ShotModel> shots);

    Task<ResultSheetDocumentModel?> CreateShooterResultSheetAsync(ShooterModel shooter, IEnumerable<ShotModel> shots);
}
