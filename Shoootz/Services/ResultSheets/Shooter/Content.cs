using System.Collections.Generic;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class Content
{
    private const float BlockSpacing = 29;

    private const int SeriesPerPage = 4;

    public static void Compose(IContainer container, ResultSheetModel sheet)
    {
        IReadOnlyList<ResultSheetShotModel> shots = sheet.Shots;
        decimal? bestDistance = Formater.FindBestDistance(shots);

        container.Column(column =>
        {
            column.Item().PaddingBottom(BlockSpacing).Element(summary => Summary.Compose(summary, shots));

            for (int index = 0; index < sheet.Series.Count; index++)
            {
                bool isFirstOfPage = index % SeriesPerPage == 0;

                if (index > 0 && isFirstOfPage)
                {
                    column.Item().PageBreak();
                }

                ResultSheetSeriesModel series = sheet.Series[index];
                column
                    .Item()
                    .ShowEntire()
                    .PaddingTop(isFirstOfPage ? 0 : BlockSpacing)
                    .Element(block => Serie.Compose(block, sheet, series, bestDistance));
            }
        });
    }
}
