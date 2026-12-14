using System.Collections.Generic;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Models.ResultSheets;
using Shoootz.Models.ResultSheets.Club;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using ClubPage = Shoootz.Services.ResultSheets.Club.Page;
using ClubShotDataMapper = Shoootz.Services.ResultSheets.Club.ShotDataMapper;
using ShooterPage = Shoootz.Services.ResultSheets.Shooter.Page;
using ShooterSheetModel = Shoootz.Models.ResultSheets.Shooter.SheetModel;
using ShooterShotDataMapper = Shoootz.Services.ResultSheets.Shooter.ShotDataMapper;

namespace Shoootz.Services.ResultSheets;

internal class ResultSheetService : IResultSheetService
{
    private const int PageRasterDpi = 150;
    private const int PrintRasterDpi = 300;

    public async Task<ResultSheetDocumentModel?> CreateClubResultSheetAsync(
        string clubName,
        IEnumerable<ShotModel> shots
    )
    {
        return await Task.Run(() =>
        {
            List<ClubSheetModel> sheets = ClubShotDataMapper.Map(clubName, shots);

            return sheets.Count == 0 ? null : CreateDocument(new ClubPage(sheets));
        });
    }

    public async Task<ResultSheetDocumentModel?> CreateShooterResultSheetAsync(
        ShooterModel shooter,
        IEnumerable<ShotModel> shots
    )
    {
        return await Task.Run(() =>
        {
            List<ShooterSheetModel> sheets = ShooterShotDataMapper.Map(shooter, shots);

            return sheets.Count == 0 ? null : CreateDocument(new ShooterPage(sheets));
        });
    }

    private static ResultSheetDocumentModel CreateDocument(IDocument document)
    {
        return new ResultSheetDocumentModel
        {
            CreatePrintImagesAsync = () =>
                Task.Run<IReadOnlyList<byte[]>>(() =>
                    [.. document.GenerateImages(new ImageGenerationSettings { RasterDpi = PrintRasterDpi })]
                ),
            Images = [.. document.GenerateImages(new ImageGenerationSettings { RasterDpi = PageRasterDpi })],
            Pdf = document.GeneratePdf(),
        };
    }
}
