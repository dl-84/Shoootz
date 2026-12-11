using System;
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
    private const float HeadHeight = 17;

    private const float IconWidth = 11;

    private const float LineWidth = 0.75f;

    private const float PictureSize = 84;

    private const float ValuePadding = 2.6f;

    public static void Compose(IContainer container, SheetModel sheet, SeriesModel series, decimal? bestDistance)
    {
        container.Row(row =>
        {
            row.Spacing(7);

            row.ConstantItem(PictureSize)
                .Height(PictureSize)
                .Element(target =>
                {
                    if (sheet.TargetGeometry is { } geometry)
                    {
                        target.Svg(SvgBuilder.Build(series.Shots, geometry));
                    }
                });

            row.RelativeItem()
                .Layers(layers =>
                {
                    layers.Layer().AlignTop().Element(header => ComposeHeader(header, series));
                    layers.PrimaryLayer().AlignBottom().Element(table => ComposeShots(table, series, bestDistance));
                });
        });
    }

    private static void ComposeHeader(IContainer container, SeriesModel series)
    {
        TimeSpan duration = series.Shots[^1].Time - series.Shots[0].Time;
        string rings = LocalizationService.Instance[nameof(Messages.ResultSheetRings)];
        string minutes = LocalizationService.Instance[nameof(Messages.ResultSheetMinutes)];

        container.Row(row =>
        {
            row.RelativeItem()
                .Text(text =>
                {
                    text.Span($"{LocalizationService.Instance[nameof(Messages.Series)]} {series.Number}")
                        .FontSize(FontSize.Normal)
                        .SemiBold();

                    if (duration > TimeSpan.Zero)
                    {
                        text.Span($"  ({Formater.Duration(duration)} {minutes})")
                            .FontSize(FontSize.Small)
                            .FontColor(Colors.Muted);
                    }
                });

            row.AutoItem()
                .Text($"{Formater.Rings(series.Shots)} {rings} ({Formater.Tenths(series.Shots)})")
                .FontSize(FontSize.Normal)
                .SemiBold();
        });
    }

    private static void ComposeIcon(IContainer container, string icon)
    {
        container.AlignMiddle().Height(FontSize.Small).Svg(icon);
    }

    private static void ComposeShot(IContainer container, ShotModel shot, bool isBest, string time)
    {
        container.Column(column =>
        {
            column.Item().Height(HeadHeight).Element(head => ComposeShotHead(head, shot, isBest));

            ComposeValue(column, time, FontSize.Small, Colors.Muted);
            ComposeValue(column, Formater.Tenths(shot.Tenths), FontSize.Normal, Colors.Black);
            ComposeValue(column, Formater.Distance(shot.Distance), FontSize.Small, Colors.Black, 0);
        });
    }

    private static void ComposeShotHead(IContainer container, ShotModel shot, bool isBest)
    {
        string? leftIcon = shot.IsManual && !isBest ? Icons.Manual : null;
        string? rightIcon = GetRightIcon(shot, isBest);

        container.Layers(layers =>
        {
            layers
                .Layer()
                .AlignMiddle()
                .Row(row =>
                {
                    row.RelativeItem()
                        .Row(left =>
                        {
                            left.RelativeItem();

                            if (leftIcon is not null)
                            {
                                left.ConstantItem(IconWidth)
                                    .PaddingRight(3)
                                    .Element(icon => ComposeIcon(icon, leftIcon));
                            }
                        });

                    row.AutoItem().Text($"{shot.Number}").FontColor(Colors.White).FontSize(FontSize.Small);

                    row.RelativeItem()
                        .Row(right =>
                        {
                            if (rightIcon is not null)
                            {
                                right
                                    .ConstantItem(IconWidth)
                                    .PaddingLeft(3)
                                    .Element(icon => ComposeIcon(icon, rightIcon));
                            }

                            right.RelativeItem();
                        });
                });

            layers
                .PrimaryLayer()
                .AlignMiddle()
                .AlignCenter()
                .Text($"{shot.Number}")
                .FontColor(isBest ? Colors.Black : Colors.Muted)
                .FontSize(FontSize.Small);
        });
    }

    private static void ComposeShots(IContainer container, SeriesModel series, decimal? bestDistance)
    {
        container.Layers(layers =>
        {
            layers.Layer().Height(HeadHeight).Background(Colors.TableHeader);
            layers.Layer().Height(HeadHeight).BorderBottom(LineWidth).BorderColor(Colors.Line);
            layers
                .PrimaryLayer()
                .Row(row =>
                {
                    for (int index = 0; index < SeriesModel.Capacity; index++)
                    {
                        bool hasShot = index < series.Shots.Count;

                        if (index > 0)
                        {
                            IContainer separator = row.ConstantItem(LineWidth);

                            if (hasShot)
                            {
                                separator.LineVertical(LineWidth).LineColor(Colors.Line);
                            }
                        }

                        if (!hasShot)
                        {
                            row.RelativeItem();
                            continue;
                        }

                        ShotModel shot = series.Shots[index];
                        bool isBest = shot.Distance is { } distance && distance == bestDistance;
                        string time =
                            index == 0
                                ? Formater.Time(shot.Time)
                                : Formater.Interval(shot.Time - series.Shots[index - 1].Time);

                        row.RelativeItem().Element(field => ComposeShot(field, shot, isBest, time));
                    }
                });
        });
    }

    private static void ComposeValue(
        ColumnDescriptor column,
        string text,
        float fontSize,
        string fontColor,
        float bottomPadding = ValuePadding
    )
    {
        column
            .Item()
            .PaddingTop(ValuePadding)
            .PaddingBottom(bottomPadding)
            .AlignCenter()
            .Text(text)
            .FontSize(fontSize)
            .FontColor(fontColor);
    }

    private static string? GetRightIcon(ShotModel shot, bool isBest)
    {
        if (isBest)
        {
            return Icons.Trophy;
        }

        return shot.IsInnerTen ? Icons.InnerTen : null;
    }
}
