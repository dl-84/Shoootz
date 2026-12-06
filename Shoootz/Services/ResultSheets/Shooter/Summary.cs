using System.Collections.Generic;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class Summary
{
    public static void Compose(IContainer container, IReadOnlyCollection<ResultSheetShotModel> shots)
    {
        ResultSheetFieldModel[] fields =
        [
            new(
                LocalizationService.Instance[nameof(Messages.ResultSheetBestDistance)],
                Formater.Distance(Formater.FindBestDistance(shots))
            ),

            new(LocalizationService.Instance[nameof(Messages.ResultSheetAverageRings)], Formater.AverageRings(shots)),

            new(
                LocalizationService.Instance[nameof(Messages.ResultSheetAverageTenthRings)],
                Formater.AverageTenths(shots)
            ),

            new(LocalizationService.Instance[nameof(Messages.ResultSheetResultTenths)], Formater.Tenths(shots)),

            new(LocalizationService.Instance[nameof(Messages.ResultSheetResult)], Formater.Rings(shots)),
        ];

        container
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingBottom(10)
            .Element(row => FieldRow.Compose(row, fields, ResultSheetFieldRowStyleModel.Summary));
    }
}
