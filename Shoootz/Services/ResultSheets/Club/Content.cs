using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Club;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Club;

internal static class Content
{
    private const float BlockSpacing = 24;

    private const float LineHeight = 14;

    private const float LineSpacing = 3;

    private const int SeriesPerLine = 6;

    private const float SeriesSeparatorWidth = 8;

    private const float SeriesWidth = 24;

    public static void Compose(IContainer container, ClubSheetModel sheet)
    {
        container.Column(column =>
        {
            column.Spacing(BlockSpacing);

            foreach (WeaponTypeGroupModel group in sheet.Groups)
            {
                column.Item().Element(block => ComposeGroup(block, group));
            }
        });
    }

    private static IContainer BodyCell(TableDescriptor table)
    {
        return table
            .Cell()
            .BorderBottom(0.75f)
            .BorderColor(Colors.Line)
            .PaddingVertical(6)
            .PaddingHorizontal(4)
            .ShowEntire();
    }

    private static void ComposeColumnTitle(IContainer container, string messageKey)
    {
        container.Text(LocalizationService.Instance[messageKey]).FontSize(FontSize.Small).FontColor(Colors.Muted);
    }

    private static void ComposeGroup(IContainer container, WeaponTypeGroupModel group)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(34);
                columns.ConstantColumn(140);
                columns.ConstantColumn(60);
                columns.RelativeColumn();
                columns.ConstantColumn(60);
            });

            table.Header(header =>
            {
                IContainer TitleCell() =>
                    header.Cell().Background(Colors.TableHeader).PaddingVertical(4).PaddingHorizontal(4);

                header
                    .Cell()
                    .ColumnSpan(5)
                    .PaddingBottom(8)
                    .Text(Formater.WeaponType(group.WeaponType))
                    .FontSize(FontSize.Medium)
                    .SemiBold();

                ComposeColumnTitle(TitleCell(), nameof(Messages.ResultSheetPlace));
                ComposeColumnTitle(TitleCell(), nameof(Messages.Name));
                ComposeColumnTitle(TitleCell().AlignCenter(), nameof(Messages.ResultSheetBestDistance));
                ComposeColumnTitle(TitleCell().AlignCenter(), nameof(Messages.ResultSheetSeries));
                ComposeColumnTitle(TitleCell().AlignRight(), nameof(Messages.ResultSheetTotal));
            });

            for (int index = 0; index < group.Shooters.Count; index++)
            {
                RankedShooterModel shooter = group.Shooters[index];

                BodyCell(table).Text($"{index + 1}.");
                BodyCell(table).Text(shooter.Name);
                BodyCell(table).AlignCenter().Text(Formater.Distance(shooter.BestDistance));
                BodyCell(table).Element(cell => ComposeSeries(cell, shooter.Series));
                BodyCell(table).Element(cell => ComposeTotal(cell, shooter));
            }
        });
    }

    private static void ComposeSeries(IContainer container, IReadOnlyList<SeriesModel> series)
    {
        container.Column(lines =>
        {
            lines.Spacing(LineSpacing);

            foreach (SeriesModel[] chunk in series.Chunk(SeriesPerLine))
            {
                lines
                    .Item()
                    .Height(LineHeight)
                    .Element(line =>
                        ComposeSeriesLine(line, chunk.Select(item => Formater.Rings(item.Shots)).ToList())
                    );
                lines
                    .Item()
                    .Height(LineHeight)
                    .Element(line =>
                        ComposeSeriesLine(line, chunk.Select(item => Formater.Tenths(item.Shots)).ToList())
                    );
            }
        });
    }

    private static void ComposeSeriesLine(IContainer container, IReadOnlyList<string> values)
    {
        container
            .AlignBottom()
            .AlignCenter()
            .Row(row =>
            {
                for (int index = 0; index < values.Count; index++)
                {
                    if (index > 0)
                    {
                        row.ConstantItem(SeriesSeparatorWidth)
                            .AlignCenter()
                            .Text("·")
                            .FontSize(FontSize.Small)
                            .FontColor(Colors.Muted);
                    }

                    row.ConstantItem(SeriesWidth)
                        .AlignCenter()
                        .Text(values[index])
                        .FontSize(FontSize.Small)
                        .FontColor(Colors.Muted);
                }
            });
    }

    private static void ComposeTotal(IContainer container, RankedShooterModel shooter)
    {
        container.Column(lines =>
        {
            lines.Spacing(LineSpacing);
            lines.Item().Height(LineHeight).AlignBottom().AlignRight().Text(Formater.Rings(shooter.Shots)).SemiBold();
            lines.Item().Height(LineHeight).AlignBottom().AlignRight().Text(Formater.Tenths(shooter.Shots)).SemiBold();
        });
    }
}
