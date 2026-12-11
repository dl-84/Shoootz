using System;
using System.Collections.Generic;
using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Common;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Shooter;

internal static class Summary
{
    private const float LineWidth = 0.75f;

    private const float RowPadding = 4;

    public static void Compose(IContainer container, IReadOnlyCollection<ShotModel> shots)
    {
        List<FieldModel> averages =
        [
            CreateField(nameof(Messages.ResultSheetAverageRings), Formater.AverageRings(shots)),
            CreateField(nameof(Messages.ResultSheetAverageTenthRings), Formater.AverageTenths(shots)),
        ];
        List<FieldModel> group =
        [
            CreateField(nameof(Messages.ResultSheetGroupDiameter), FormatGroupDiameter(shots)),
            CreateField(nameof(Messages.ResultSheetGroupPosition), FormatGroupPosition(shots)),
        ];
        List<FieldModel> totalRings = [CreateField(nameof(Messages.ResultSheetTotal), Formater.Rings(shots))];
        List<FieldModel> totalTenths = [CreateField(nameof(Messages.ResultSheetTotalTenths), Formater.Tenths(shots))];

        container
            .BorderBottom(1)
            .BorderColor(Colors.Black)
            .PaddingBottom(7)
            .Column(column =>
            {
                column.Item().Row(row => ComposeColumns(row, averages, group, false));
                column.Item().PaddingTop(RowPadding).LineHorizontal(LineWidth).LineColor(Colors.Line);
                column.Item().PaddingTop(7).Row(row => ComposeColumns(row, totalRings, totalTenths, true));
            });
    }

    private static void ComposeColumn(IContainer container, IReadOnlyList<FieldModel> fields, bool isEmphasized)
    {
        container.Column(column =>
        {
            for (int index = 0; index < fields.Count; index++)
            {
                bool isFirst = index == 0;
                bool isLast = index == fields.Count - 1;
                IContainer line = column.Item();

                if (!isLast)
                {
                    line = line.BorderBottom(LineWidth).BorderColor(Colors.Line).PaddingBottom(RowPadding);
                }

                if (!isFirst)
                {
                    line = line.PaddingTop(RowPadding);
                }

                ComposeField(line, fields[index], isEmphasized);
            }
        });
    }

    private static void ComposeColumns(
        RowDescriptor row,
        IReadOnlyList<FieldModel> left,
        IReadOnlyList<FieldModel> right,
        bool isEmphasized
    )
    {
        row.Spacing(24);
        row.RelativeItem().Element(column => ComposeColumn(column, left, isEmphasized));
        row.RelativeItem().Element(column => ComposeColumn(column, right, isEmphasized));
    }

    private static void ComposeField(IContainer container, FieldModel field, bool isEmphasized)
    {
        FontWeight weight = isEmphasized ? FontWeight.SemiBold : FontWeight.Normal;

        container
            .DefaultTextStyle(style => style.FontSize(FontSize.Normal).Weight(weight))
            .Row(row =>
            {
                row.AutoItem().Text(field.Label).FontColor(isEmphasized ? Colors.Black : Colors.Muted);
                row.RelativeItem().AlignRight().Text(field.Value);
            });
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
}
