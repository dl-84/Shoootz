using System;
using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Services.ResultSheets.Common;

internal static class Footer
{
    public static void Compose(IContainer container)
    {
        container
            .BorderTop(0.75f)
            .BorderColor(Colors.Line)
            .PaddingTop(6)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text(LocalizationService.Instance[nameof(Messages.ResultSheetManualLegend)])
                    .FontColor(Colors.Muted)
                    .FontSize(FontSize.Small);

                row.RelativeItem()
                    .AlignCenter()
                    .Text(
                        string.Format(
                            CultureInfo.CurrentCulture,
                            LocalizationService.Instance[nameof(Messages.ResultSheetCreatedBy)],
                            Formater.Date(DateTime.Now)
                        )
                    )
                    .FontColor(Colors.Muted)
                    .FontSize(FontSize.Small);

                row.RelativeItem()
                    .AlignRight()
                    .Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(FontSize.Small).FontColor(Colors.Muted));
                        text.Span($"{LocalizationService.Instance[nameof(Messages.ResultSheetPage)]} ");
                        text.CurrentPageNumber();
                        text.Span($" {LocalizationService.Instance[nameof(Messages.ResultSheetPageOf)]} ");
                        text.TotalPages();
                    });
            });
    }
}
