using System.Collections.Generic;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class FieldRow
{
    private const float EmphasizedValueHeight = 29;

    private const float LineWidth = 0.75f;

    private const float RowHeightPadding = 4;

    public static void Compose(
        IContainer container,
        IReadOnlyList<ResultSheetFieldModel> fields,
        ResultSheetFieldRowStyleModel style
    )
    {
        float headHeight = style.LabelFontSize + RowHeightPadding;

        container.Row(row =>
        {
            for (int index = 0; index < fields.Count; index++)
            {
                ResultSheetFieldModel field = fields[index];
                bool isEmphasized = style.EmphasisFromIndex is { } emphasisFrom && index >= emphasisFrom;
                bool isRightAligned = style.HasContinuousLine && index == fields.Count - 1;

                if (index > 0)
                {
                    IContainer gap = row.RelativeItem();

                    if (style.HasContinuousLine)
                    {
                        gap.Column(line =>
                            line.Item().Height(headHeight).BorderBottom(LineWidth).BorderColor(Colors.Line)
                        );
                    }

                    if (style.HasSeparators)
                    {
                        gap.AlignCenter().LineVertical(LineWidth).LineColor(Colors.Line);
                    }
                }

                row.AutoItem()
                    .Column(column =>
                    {
                        IContainer head = column
                            .Item()
                            .Height(headHeight)
                            .BorderBottom(LineWidth)
                            .BorderColor(Colors.Line)
                            .PaddingHorizontal(style.LabelOverhang);
                        (isRightAligned ? head.AlignRight() : head.AlignCenter())
                            .Text(field.Label)
                            .FontSize(style.LabelFontSize)
                            .FontColor(Colors.Muted);

                        IContainer body = (
                            style.EmphasisFromIndex is null
                                ? column.Item().PaddingTop(3)
                                : column.Item().PaddingTop(3).Height(EmphasizedValueHeight).AlignMiddle()
                        ).PaddingHorizontal(style.LabelOverhang);
                        (isRightAligned ? body.AlignRight() : body.AlignCenter())
                            .Text(field.Value)
                            .FontSize(isEmphasized ? FontSize.Large : FontSize.Normal)
                            .FontColor(field.Value == "0" ? Colors.Muted : Colors.Black);
                    });
            }
        });
    }
}
