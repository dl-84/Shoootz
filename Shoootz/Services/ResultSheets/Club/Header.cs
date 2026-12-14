using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.ResultSheets.Club;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Services.ResultSheets.Club;

internal static class Header
{
    private const float FieldSpacing = 32;

    public static void Compose(IContainer container, ClubSheetModel sheet)
    {
        container
            .PaddingBottom(20)
            .BorderBottom(1)
            .PaddingBottom(14)
            .Row(row =>
            {
                row.RelativeItem()
                    .Column(title =>
                    {
                        if (sheet.Competition is { } competition)
                        {
                            title.Item().Text(competition).FontColor(Colors.Muted);
                        }

                        title.Item().Text(sheet.ClubName).FontSize(FontSize.Large).SemiBold();
                    });
                row.AutoItem()
                    .AlignBottom()
                    .Row(fields =>
                    {
                        fields.Spacing(FieldSpacing);
                        fields
                            .AutoItem()
                            .Column(field =>
                            {
                                ComposeLabel(field.Item(), nameof(Messages.Shooters));
                                field.Item().AlignCenter().Text($"{sheet.ShooterCount}");
                            });
                        fields
                            .AutoItem()
                            .Column(field =>
                            {
                                ComposeLabel(field.Item(), nameof(Messages.Date));
                                field.Item().AlignRight().Text(Formater.Date(sheet.Date));
                            });
                    });
            });
    }

    private static void ComposeLabel(IContainer container, string messageKey)
    {
        container
            .AlignRight()
            .Text(LocalizationService.Instance[messageKey])
            .FontSize(FontSize.Small)
            .FontColor(Colors.Muted);
    }
}
