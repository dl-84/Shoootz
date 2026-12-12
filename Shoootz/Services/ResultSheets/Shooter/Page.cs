using System.Collections.Generic;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Services.ResultSheets.Common;
using Colors = Shoootz.Services.ResultSheets.Common.Colors;

namespace Shoootz.Services.ResultSheets.Shooter;

internal class Page(IReadOnlyList<SheetModel> sheets) : IDocument
{
    public void Compose(IDocumentContainer container)
    {
        foreach (SheetModel sheet in sheets)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.75f, Unit.Centimetre);
                page.DefaultTextStyle(style =>
                    style.FontFamily(Font.Family).FontSize(FontSize.Normal).FontColor(Colors.Black)
                );
                page.Header().Column(header => header.Item().ShowOnce().Element(first => Header.Compose(first, sheet)));
                page.Content().Element(content => Content.Compose(content, sheet));
                page.Footer().Element(footer => Footer.Compose(footer, sheet.Shots));
            });
        }
    }

    public DocumentMetadata GetMetadata()
    {
        return DocumentMetadata.Default;
    }
}
