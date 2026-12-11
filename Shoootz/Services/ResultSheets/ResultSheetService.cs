using System.Collections.Generic;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Models.ResultSheets;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets.Shooter;

namespace Shoootz.Services.ResultSheets;

internal class ResultSheetService : IResultSheetService
{
    private const int PageRasterDpi = 150;
    private const int PrintRasterDpi = 300;

    public async Task<ResultSheetDocumentModel?> CreateShooterResultSheetAsync(
        ShooterModel shooter,
        IEnumerable<ShotModel> shots
    )
    {
        return await Task.Run(() =>
        {
            List<SheetModel> sheets = ShotDataMapper.Map(shooter, shots);

            if (sheets.Count == 0)
            {
                return null;
            }

            Page document = new(sheets);

            return new ResultSheetDocumentModel
            {
                CreatePrintImagesAsync = () =>
                    Task.Run<IReadOnlyList<byte[]>>(() =>
                        [.. document.GenerateImages(new ImageGenerationSettings { RasterDpi = PrintRasterDpi })]
                    ),
                Images = [.. document.GenerateImages(new ImageGenerationSettings { RasterDpi = PageRasterDpi })],
                Pdf = document.GeneratePdf(),
            };
        });
    }
}
