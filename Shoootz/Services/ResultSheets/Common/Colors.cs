namespace Shoootz.Services.ResultSheets.Common;

internal static class Colors
{
    public const string Black = "#000000";

    public const string Line = "#6b7c83";

    public const string Muted = "#404040";

    public const string ShotDefault = "#3d9b4f";

    public const string ShotNine = "#ffd60a";

    public const string ShotTen = "#a8141b";

    public const string TableHeader = "#eef1f2";

    public const string TargetCenter = "#ffffff";

    public const string TargetFace = "#111111";

    public const string TargetPaper = "#fbf3c6";

    public const string TargetRingDark = "#8c8766";

    public const string TargetRingLight = "#c9c9c9";

    public const string TotalBackground = "#2f6690";

    public const string White = "#ffffff";

    public static string GetPellet(int rings)
    {
        return rings switch
        {
            >= 10 => ShotTen,
            9 => ShotNine,
            _ => ShotDefault,
        };
    }
}
