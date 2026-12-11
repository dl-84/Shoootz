using System;
using System.Collections.Generic;
using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class Summary
{
    private const float BlockSpacing = 8;

    private const float GroupPositionWidthFactor = 2;

    public static void Compose(IContainer container, SheetModel sheet)
    {
        IReadOnlyList<ShotModel> shots = sheet.Shots;
        List<FieldModel> totals =
        [
            CreateField(nameof(Messages.ResultSheetTotal), Formater.Rings(shots)),
            CreateField(nameof(Messages.ResultSheetTotalTenths), Formater.Tenths(shots)),
        ];
        List<FieldModel> averages =
        [
            CreateField(nameof(Messages.ResultSheetAverageRings), Formater.AverageRings(shots)),
            CreateField(nameof(Messages.ResultSheetAverageTenthRings), Formater.AverageTenths(shots)),
            CreateField(nameof(Messages.ResultSheetShootingTime), FormatShootingTime(sheet)),
        ];
        List<FieldModel> group =
        [
            CreateField(nameof(Messages.ResultSheetGroupDiameter), FormatGroupDiameter(shots)),
            CreateField(nameof(Messages.ResultSheetGroupPosition), FormatGroupPosition(shots)),
        ];

        container.Column(column =>
        {
            column.Spacing(BlockSpacing);
            column.Item().Row(row => ComposeTotals(row, totals));
            column.Item().Row(row => ComposeFacts(row, averages, group));
        });
    }

    private static void ComposeFacts(
        RowDescriptor row,
        IReadOnlyList<FieldModel> averages,
        IReadOnlyList<FieldModel> group
    )
    {
        row.Spacing(FieldTile.Gap);
        row.RelativeItem().Row(left => ComposeTiles(left, averages, 1));
        row.RelativeItem().Row(right => ComposeTiles(right, group, GroupPositionWidthFactor));
    }

    private static void ComposeTiles(RowDescriptor row, IReadOnlyList<FieldModel> fields, float lastWidthFactor)
    {
        row.Spacing(FieldTile.Gap);

        for (int index = 0; index < fields.Count; index++)
        {
            FieldModel field = fields[index];
            bool isLast = index == fields.Count - 1;

            row.RelativeItem(isLast ? lastWidthFactor : 1)
                .Element(tile => FieldTile.Compose(tile, field, FieldTileStyleModel.Fact));
        }
    }

    private static void ComposeTotals(RowDescriptor row, IReadOnlyList<FieldModel> totals)
    {
        row.Spacing(FieldTile.Gap);

        foreach (FieldModel total in totals)
        {
            row.RelativeItem().Element(tile => FieldTile.Compose(tile, total, FieldTileStyleModel.Total));
        }
    }

    private static FieldModel CreateField(string messageKey, string value)
    {
        return new FieldModel { Label = LocalizationService.Instance[messageKey], Value = value };
    }

    private static string FormatGroupDiameter(IReadOnlyCollection<ShotModel> shots)
    {
        double? diameter = Statistics.GroupDiameter(shots);

        return diameter is null ? Formater.Dash : FormatMillimeters(diameter.Value);
    }

    private static string FormatGroupPosition(IReadOnlyCollection<ShotModel> shots)
    {
        ShotPositionModel? center = Statistics.GroupCenter(shots);

        if (center is null)
        {
            return Formater.Dash;
        }

        string horizontalKey =
            center.HorizontalMillimeters < 0 ? nameof(Messages.ResultSheetLeft) : nameof(Messages.ResultSheetRight);
        string verticalKey =
            center.VerticalMillimeters < 0 ? nameof(Messages.ResultSheetLow) : nameof(Messages.ResultSheetHigh);

        return $"{FormatMillimeters(Math.Abs(center.HorizontalMillimeters))} {LocalizationService.Instance[horizontalKey]} • "
            + $"{FormatMillimeters(Math.Abs(center.VerticalMillimeters))} {LocalizationService.Instance[verticalKey]}";
    }

    private static string FormatMillimeters(double value)
    {
        return $"{value.ToString("0.00", CultureInfo.CurrentCulture)} mm";
    }

    private static string FormatShootingTime(SheetModel sheet)
    {
        TimeSpan total = TimeSpan.Zero;

        foreach (SeriesModel series in sheet.Series)
        {
            total += series.Shots[^1].Time - series.Shots[0].Time;
        }

        string minutes = LocalizationService.Instance[nameof(Messages.ResultSheetMinutes)];

        return total > TimeSpan.Zero ? $"{Formater.Duration(total)} {minutes}" : Formater.Dash;
    }
}
