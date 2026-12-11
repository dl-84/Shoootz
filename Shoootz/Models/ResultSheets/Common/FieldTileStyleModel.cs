using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.Models.ResultSheets.Common;

internal class FieldTileStyleModel
{
    public static readonly FieldTileStyleModel Distribution = new()
    {
        Background = Colors.TableHeader,
        LabelColor = Colors.Muted,
        LabelFontSize = FontSize.Small,
        LabelHeight = 14,
        ValueFontSize = FontSize.Normal,
        ValueHeight = 18,
    };

    public static readonly FieldTileStyleModel Fact = new()
    {
        Background = Colors.TableHeader,
        LabelColor = Colors.Muted,
        LabelFontSize = FontSize.Small,
        LabelHeight = 16,
        ValueFontSize = FontSize.Normal,
        ValueHeight = 24,
    };

    public static readonly FieldTileStyleModel Total = new()
    {
        Background = Colors.TotalBackground,
        IsValueBold = true,
        LabelColor = Colors.White,
        LabelFontSize = FontSize.Normal,
        LabelHeight = 16,
        ValueColor = Colors.White,
        ValueFontSize = FontSize.Medium,
        ValueHeight = 24,
    };

    public required string Background { get; init; }

    public bool IsValueBold { get; init; }

    public required string LabelColor { get; init; }

    public required float LabelFontSize { get; init; }

    public required float LabelHeight { get; init; }

    public string ValueColor { get; init; } = Colors.Black;

    public required float ValueFontSize { get; init; }

    public required float ValueHeight { get; init; }
}
