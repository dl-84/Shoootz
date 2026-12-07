using System.Collections.Generic;

namespace Shoootz.Models.ResultSheets;

internal class ResultSheetDocumentModel
{
    public required IReadOnlyList<byte[]> Images { get; init; }

    public required byte[] Pdf { get; init; }
}
