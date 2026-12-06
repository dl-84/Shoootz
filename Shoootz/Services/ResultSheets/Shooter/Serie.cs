using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Services.ResultSheets.Common;
using Colors = Shoootz.Services.ResultSheets.Common.Colors;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class Serie
{
    private const float LineWidth = 0.75f;

    private const float PictureSize = 84;

    private const float TableBottomOffset = -5;

    public static void Compose(
        IContainer container,
        ResultSheetModel sheet,
        ResultSheetSeriesModel series,
        decimal? bestDistance
    )
    {
        container.Row(row =>
        {
            row.Spacing(7);

            row.ConstantItem(PictureSize)
                .Column(picture =>
                {
                    picture
                        .Item()
                        .Height(16)
                        .Text($"{LocalizationService.Instance[nameof(Messages.Series)]} {series.Number}")
                        .FontSize(FontSize.Normal)
                        .SemiBold();
                    IContainer target = picture.Item().Width(PictureSize).Height(PictureSize);

                    if (sheet.TargetGeometry is { } geometry)
                    {
                        target.Svg(SvgBuilder.BuildSeries(series.Shots, geometry));
                    }
                });

            row.RelativeItem()
                .AlignBottom()
                .PaddingBottom(TableBottomOffset)
                .Element(table => ComposeTable(table, series, bestDistance));
        });
    }

    private static void ComposeShot(IContainer container, ResultSheetShotModel shot, bool isBest)
    {
        container.Column(column =>
        {
            column
                .Item()
                .BorderBottom(LineWidth)
                .BorderColor(Colors.Line)
                .PaddingBottom(3)
                .AlignCenter()
                .Row(head =>
                {
                    if (isBest)
                    {
                        head.ConstantItem(11).AlignMiddle().PaddingRight(3).Height(FontSize.Small).Svg(Icons.Trophy);
                    }

                    head.AutoItem()
                        .Text($"{(shot.IsManual ? "*" : string.Empty)}{shot.Number}")
                        .FontColor(isBest ? Colors.Black : Colors.Muted)
                        .FontSize(FontSize.Small);
                });

            ComposeValue(column, Formater.Time(shot.Time), FontSize.Small, true);
            ComposeValue(column, $"{shot.Rings}", FontSize.Normal, false);
            ComposeValue(column, Formater.Tenths(shot.Tenths), FontSize.Normal, false);
            ComposeValue(column, Formater.Distance(shot.Distance), FontSize.Normal, false);
        });
    }

    private static void ComposeTable(IContainer container, ResultSheetSeriesModel series, decimal? bestDistance)
    {
        container.Column(column =>
        {
            column
                .Item()
                .Row(row =>
                {
                    row.RelativeItem();
                    row.AutoItem()
                        .Text(
                            $"{Formater.Rings(series.Shots)} {LocalizationService.Instance[nameof(Messages.ResultSheetRings)]} "
                                + $"({Formater.Tenths(series.Shots)})"
                        )
                        .FontSize(FontSize.Normal)
                        .SemiBold();
                });
            column.Item().PaddingTop(8).Element(shots => ComposeShots(shots, series, bestDistance));
        });
    }

    private static void ComposeShots(IContainer container, ResultSheetSeriesModel series, decimal? bestDistance)
    {
        container.Row(row =>
        {
            for (int index = 0; index < ResultSheetSeriesModel.Capacity; index++)
            {
                if (index >= series.Shots.Count)
                {
                    row.RelativeItem();
                    row.AutoItem().Text("00:00:00").FontSize(FontSize.Small).FontColor(QuestPDF.Helpers.Colors.White);
                    continue;
                }

                ResultSheetShotModel shot = series.Shots[index];
                bool isBest = shot.Distance is { } distance && distance == bestDistance;

                if (index > 0)
                {
                    row.RelativeItem().PaddingBottom(5).AlignCenter().LineVertical(LineWidth).LineColor(Colors.Line);
                }

                row.AutoItem().Element(field => ComposeShot(field, shot, isBest));
            }
        });
    }

    private static void ComposeValue(ColumnDescriptor column, string text, float fontSize, bool isMuted)
    {
        column
            .Item()
            .PaddingVertical(3.3f)
            .AlignCenter()
            .Text(text)
            .FontSize(fontSize)
            .FontColor(isMuted ? Colors.Muted : Colors.Black);
    }
}
