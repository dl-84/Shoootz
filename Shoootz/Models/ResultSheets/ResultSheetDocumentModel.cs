using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Shoootz.Models.ResultSheets;

internal class ResultSheetDocumentModel
{
    public required Func<Task<IReadOnlyList<byte[]>>> CreatePrintImagesAsync { get; init; }

    public required IReadOnlyList<byte[]> Images { get; init; }

    public required byte[] Pdf { get; init; }
}
