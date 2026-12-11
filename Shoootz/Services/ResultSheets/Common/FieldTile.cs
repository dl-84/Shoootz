using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class FieldTile
{
    public const float CornerRadius = 2;

    public const float Gap = 1.5f;

    public static void Compose(IContainer container, FieldModel field, FieldTileStyleModel style)
    {
        string valueColor = field.Value == Formater.Dash ? Colors.Muted : style.ValueColor;

        container.Column(column =>
        {
            column.Spacing(Gap);
            column
                .Item()
                .Height(style.LabelHeight)
                .Background(style.Background)
                .CornerRadius(CornerRadius)
                .AlignMiddle()
                .AlignCenter()
                .Text(field.Label)
                .FontSize(style.LabelFontSize)
                .FontColor(style.LabelColor);

            IContainer value = column
                .Item()
                .Height(style.ValueHeight)
                .Background(style.Background)
                .CornerRadius(CornerRadius)
                .AlignMiddle()
                .AlignCenter();
            TextSpanDescriptor text = value.Text(field.Value).FontSize(style.ValueFontSize).FontColor(valueColor);

            if (style.IsValueBold)
            {
                text.SemiBold();
            }
        });
    }
}
