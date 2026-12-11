using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Common;

internal static class Footer
{
    private const float IconWidth = 10;

    private const float LegendEntrySpacing = 24;

    private const string ProgramName = "Shoootz";

    public static void Compose(IContainer container, IReadOnlyCollection<ShotModel> shots)
    {
        container
            .BorderTop(0.75f)
            .BorderColor(Colors.Line)
            .PaddingTop(6)
            .Row(row =>
            {
                row.RelativeItem(3).Element(legend => ComposeLegend(legend, shots));
                row.RelativeItem().AlignRight().Element(ComposePageNumber);
            });
    }

    private static void ComposeLegend(IContainer container, IReadOnlyCollection<ShotModel> shots)
    {
        container.Row(row =>
        {
            if (shots.Any(shot => shot.Distance is not null))
            {
                ComposeLegendEntry(row, Icons.Trophy, nameof(Messages.ResultSheetBestShot));
            }

            if (shots.Any(shot => shot.IsInnerTen))
            {
                ComposeLegendEntry(row, Icons.InnerTen, nameof(Messages.ResultSheetInnerTen));
            }

            if (shots.Any(shot => shot.IsManual))
            {
                ComposeLegendEntry(row, Icons.Manual, nameof(Messages.ResultSheetManual));
            }
        });
    }

    private static void ComposeLegendEntry(RowDescriptor row, string icon, string messageKey)
    {
        row.ConstantItem(IconWidth).AlignMiddle().Height(FontSize.Small).Svg(icon);
        row.AutoItem()
            .PaddingLeft(3)
            .PaddingRight(LegendEntrySpacing)
            .Text(LocalizationService.Instance[messageKey])
            .FontColor(Colors.Muted)
            .FontSize(FontSize.Small);
    }

    private static void ComposePageNumber(IContainer container)
    {
        container.Text(text =>
        {
            text.DefaultTextStyle(style => style.FontSize(FontSize.Small).FontColor(Colors.Muted));
            text.Span($"{ProgramName}   ·   {LocalizationService.Instance[nameof(Messages.ResultSheetPage)]} ");
            text.CurrentPageNumber();
            text.Span($" {LocalizationService.Instance[nameof(Messages.ResultSheetPageOf)]} ");
            text.TotalPages();
        });
    }
}
