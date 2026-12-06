using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class Header
{
    private const float DistributionWidth = 364;

    private const float TargetSize = 106;

    public static void Compose(IContainer container, ResultSheetModel sheet)
    {
        IReadOnlyList<ResultSheetShotModel> shots = sheet.Shots;

        container
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingBottom(8)
            .Row(row =>
            {
                IContainer target = row.ConstantItem(TargetSize).AlignMiddle().Width(TargetSize).Height(TargetSize);

                if (sheet.TargetGeometry is { } geometry)
                {
                    target.Svg(SvgBuilder.BuildOverview(shots, geometry));
                }

                row.RelativeItem()
                    .AlignMiddle()
                    .Column(data =>
                    {
                        data.Item().AlignRight().Text(GetShooterName(sheet)).FontSize(FontSize.Large).SemiBold();
                        data.Item().PaddingTop(5).AlignRight().Element(fields => ComposeFields(fields, sheet));
                        data.Item()
                            .PaddingTop(20)
                            .AlignRight()
                            .Element(distribution => ComposeDistribution(distribution, shots));
                    });
            });
    }

    private static void ComposeDistribution(IContainer container, IReadOnlyList<ResultSheetShotModel> shots)
    {
        List<ResultSheetFieldModel> fields =
        [
            .. Enumerable
                .Range(0, 11)
                .Reverse()
                .Select(ring => new ResultSheetFieldModel($"{ring}", $"{shots.Count(shot => shot.Rings == ring)}")),

            new (LocalizationService.Instance[nameof(Messages.ResultSheetCount)], $"{shots.Count}"),
        ];

        container
            .Width(DistributionWidth)
            .Column(column =>
                column.Item().Element(row => FieldRow.Compose(row, fields, ResultSheetFieldRowStyleModel.Distribution))
            );
    }

    private static void ComposeFields(IContainer container, ResultSheetModel sheet)
    {
        ResultSheetFieldModel[] fields =
        [
            new(LocalizationService.Instance[nameof(Messages.Club)], Formater.Value(sheet.Shooter.Club)),
            new(LocalizationService.Instance[nameof(Messages.ResultSheetDiscType)], Formater.Value(sheet.DiscType)),
            new(LocalizationService.Instance[nameof(Messages.Date)], Formater.Date(sheet.Date)),
        ];

        container.Row(row =>
        {
            row.Spacing(22);

            foreach (ResultSheetFieldModel field in fields)
            {
                row.AutoItem()
                    .Column(column =>
                    {
                        column.Item().AlignRight().Text(field.Label).FontSize(FontSize.Small).FontColor(Colors.Muted);
                        column.Item().AlignRight().Text(field.Value).FontSize(FontSize.Normal);
                    });
            }
        });
    }

    private static string GetShooterName(ResultSheetModel sheet)
    {
        return string.Join(
            " ",
            new[] { sheet.Shooter.Firstname, sheet.Shooter.Lastname }.Where(name => !string.IsNullOrWhiteSpace(name))
        );
    }
}
