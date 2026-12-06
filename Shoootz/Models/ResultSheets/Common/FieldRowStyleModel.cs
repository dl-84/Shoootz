namespace Shoootz.Models.ResultSheets.Common;

internal class FieldRowStyleModel
{
    public static readonly FieldRowStyleModel Distribution = new()
    {
        HasContinuousLine = true,
        LabelFontSize = 8,
    };

    public static readonly FieldRowStyleModel Summary = new()
    {
        EmphasisFromIndex = 3,
        HasSeparators = true,
        LabelFontSize = 10,
        LabelOverhang = 10,
    };

    public int? EmphasisFromIndex { get; init; }

    public bool HasContinuousLine { get; init; }

    public bool HasSeparators { get; init; }

    public float LabelFontSize { get; init; }

    public float LabelOverhang { get; init; }
}
