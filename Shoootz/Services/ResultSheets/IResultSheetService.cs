using System.Collections.Generic;
using System.Threading.Tasks;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;

namespace Shoootz.Services.ResultSheets;

internal interface IResultSheetService
{
    Task<byte[]?> CreateShooterResultSheetAsync(ShooterModel shooter, IEnumerable<ShotModel> shots);
}
