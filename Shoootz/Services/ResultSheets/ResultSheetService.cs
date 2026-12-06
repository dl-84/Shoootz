using System.Collections.Generic;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets.Shooter;

namespace Shoootz.Services.ResultSheets;

internal class ResultSheetService : IResultSheetService
{
    public async Task<byte[]?> CreateShooterResultSheetAsync(ShooterModel shooter, IEnumerable<ShotModel> shots)
    {
        return await Task.Run(() =>
        {
            ResultSheetModel? sheet = ShotDataMapper.Map(shooter, shots);

            return sheet is null ? null : new Page(sheet).GeneratePdf();
        });
    }
}
