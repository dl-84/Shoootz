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
    private const float DetailHeight = 16;

    private const float HeadHeight = 16;

    private const float IconWidth = 11;

    private const float PictureSize = 96;

    private const float SeparatorBleed = 0.5f;

    private const float SeparatorOverlap = FieldTile.Gap;

    private const float TenthsHeight = 24;

    public static void Compose(IContainer container, SheetModel sheet, SeriesModel series, decimal? bestDistance)
    {
        container.Row(row =>
        {
            row.Spacing(8);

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
                    layers.Layer().AlignTop().Height(HeadHeight).Element(header => ComposeHeader(header, series));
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

    private static void ComposeShot(
        IContainer container,
        ShotModel shot,
        bool isBest,
        string time,
        bool hasLeftSeparator,
        bool hasRightSeparator
    )
    {
        container.Column(column =>
        {
            IContainer head = column
                .Item()
                .Height(HeadHeight)
                .Background(Colors.TableHeader)
                .CornerRadiusTopLeft(FieldTile.CornerRadius)
                .CornerRadiusTopRight(FieldTile.CornerRadius);
            head = hasLeftSeparator ? head : head.CornerRadiusBottomLeft(FieldTile.CornerRadius);
            head = hasRightSeparator ? head : head.CornerRadiusBottomRight(FieldTile.CornerRadius);
            head.Element(content => ComposeShotHead(content, shot, isBest));

            column
                .Item()
                .Column(body =>
                {
                    ComposeValue(body, time, FontSize.Small, Colors.Muted, DetailHeight);
                    ComposeValue(body, Formater.Tenths(shot.Tenths), FontSize.Normal, Colors.Black, TenthsHeight);
                    ComposeValue(body, Formater.Distance(shot.Distance), FontSize.Small, Colors.Black, DetailHeight);
                });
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

                    row.AutoItem().Text($"{shot.Number}").FontColor(Colors.TableHeader).FontSize(FontSize.Small);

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
        container.Row(row =>
        {
            for (int index = 0; index < SeriesModel.Capacity; index++)
            {
                if (index > 0)
                {
                    bool hasShot = index < series.Shots.Count;
                    row.ConstantItem(FieldTile.Gap)
                        .Column(separator =>
                        {
                            separator.Item().Height(HeadHeight - SeparatorOverlap);

                            if (hasShot)
                            {
                                separator
                                    .Item()
                                    .Height(SeparatorOverlap)
                                    .Unconstrained()
                                    .OffsetX(-SeparatorBleed)
                                    .Width(FieldTile.Gap + (2 * SeparatorBleed))
                                    .Height(SeparatorOverlap)
                                    .Background(Colors.TableHeader);
                                separator
                                    .Item()
                                    .Height(DetailHeight + TenthsHeight + DetailHeight)
                                    .Background(Colors.TableHeader);
                            }
                        });
                }

                if (index >= series.Shots.Count)
                {
                    row.RelativeItem();
                    continue;
                }

                ShotModel shot = series.Shots[index];
                bool isBest = shot.Distance is { } distance && distance == bestDistance;
                string time =
                    index == 0 ? Formater.Time(shot.Time) : Formater.Interval(shot.Time - series.Shots[index - 1].Time);

                bool hasLeftSeparator = index > 0;
                bool hasRightSeparator = index + 1 < series.Shots.Count;
                row.RelativeItem()
                    .Element(field => ComposeShot(field, shot, isBest, time, hasLeftSeparator, hasRightSeparator));
            }
        });
    }

    private static void ComposeValue(
        ColumnDescriptor column,
        string text,
        float fontSize,
        string fontColor,
        float height
    )
    {
        column.Item().Height(height).AlignMiddle().AlignCenter().Text(text).FontSize(fontSize).FontColor(fontColor);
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
