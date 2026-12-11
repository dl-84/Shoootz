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

    public static void Compose(IContainer container, SheetModel sheet)
    {
        IReadOnlyList<ShotModel> shots = sheet.Shots;

        container
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingBottom(8)
            .Row(row =>
            {
                IContainer target = row.ConstantItem(TargetSize).AlignMiddle().Width(TargetSize).Height(TargetSize);

                if (sheet.TargetGeometry is { } geometry)
                {
                    target.Svg(SvgBuilder.Build(shots, geometry));
                }

                row.RelativeItem()
                    .AlignMiddle()
                    .Column(data =>
                    {
                        if (sheet.Competition is { } competition)
                        {
                            data.Item()
                                .AlignRight()
                                .Text(competition)
                                .FontSize(FontSize.Normal)
                                .FontColor(Colors.Muted);
                        }

                        data.Item().AlignRight().Text(GetShooterName(sheet)).FontSize(FontSize.Large).SemiBold();
                        data.Item().PaddingTop(5).AlignRight().Element(fields => ComposeFields(fields, sheet));
                        data.Item()
                            .PaddingTop(20)
                            .AlignRight()
                            .Element(distribution => ComposeDistribution(distribution, shots));
                    });
            });
    }

    private static void ComposeDistribution(IContainer container, IReadOnlyList<ShotModel> shots)
    {
        List<FieldModel> fields =
        [
            CreateField(nameof(Messages.ResultSheetInnerTenAbbreviation), FormatCount(Statistics.InnerTens(shots))),
            .. Enumerable
                .Range(0, 11)
                .Reverse()
                .Select(ring => new FieldModel
                {
                    Label = $"{ring}",
                    Value = FormatCount(shots.Count(shot => shot.Rings == ring)),
                }),
            CreateField(nameof(Messages.ResultSheetCount), $"{shots.Count}"),
        ];

        container
            .Width(DistributionWidth)
            .Column(column =>
                column.Item().Element(row => FieldRow.Compose(row, fields, FieldRowStyleModel.Distribution))
            );
    }

    private static void ComposeFields(IContainer container, SheetModel sheet)
    {
        List<FieldModel> fields = [CreateField(nameof(Messages.Club), Formater.Value(sheet.Shooter.Club))];

        if (!string.IsNullOrWhiteSpace(sheet.Shooter.Team))
        {
            fields.Add(CreateField(nameof(Messages.ResultSheetTeam), sheet.Shooter.Team));
        }

        fields.Add(CreateField(nameof(Messages.ResultSheetDiscType), Formater.DiscType(sheet.DiscType)));
        fields.Add(CreateField(nameof(Messages.Date), Formater.Date(sheet.Date)));

        container.Row(row =>
        {
            row.Spacing(16);

            foreach (FieldModel field in fields)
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

    private static FieldModel CreateField(string messageKey, string value)
    {
        return new FieldModel { Label = LocalizationService.Instance[messageKey], Value = value };
    }

    private static string FormatCount(int count)
    {
        return count == 0 ? Formater.Dash : $"{count}";
    }

    private static string GetShooterName(SheetModel sheet)
    {
        return string.Join(
            " ",
            new[] { sheet.Shooter.Firstname, sheet.Shooter.Lastname }.Where(name => !string.IsNullOrWhiteSpace(name))
        );
    }
}
