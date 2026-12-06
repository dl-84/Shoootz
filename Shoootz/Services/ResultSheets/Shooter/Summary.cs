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
    public static void Compose(IContainer container, IReadOnlyCollection<ShotModel> shots)
    {
        FieldModel[] fields =
        [
            new()
            {
                Label = LocalizationService.Instance[nameof(Messages.ResultSheetBestDistance)],
                Value = Formater.Distance(Formater.FindBestDistance(shots)),
            },
            new()
            {
                Label = LocalizationService.Instance[nameof(Messages.ResultSheetAverageRings)],
                Value = Formater.AverageRings(shots),
            },
            new()
            {
                Label = LocalizationService.Instance[nameof(Messages.ResultSheetAverageTenthRings)],
                Value = Formater.AverageTenths(shots),
            },
            new()
            {
                Label = LocalizationService.Instance[nameof(Messages.ResultSheetResultTenths)],
                Value = Formater.Tenths(shots),
            },
            new()
            {
                Label = LocalizationService.Instance[nameof(Messages.ResultSheetResult)],
                Value = Formater.Rings(shots),
            },
        ];

        container
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingBottom(10)
            .Element(row => FieldRow.Compose(row, fields, FieldRowStyleModel.Summary));
    }
}
