namespace Shoootz.Services.ResultSheets.Common;

internal static class Colors
{
    public const string Black = "#000000";

    public const string Line = "#6b7c83";

    public const string Muted = "#404040";

    public const string ShotDefault = "#3d9b4f";

    public const string ShotNine = "#ffd60a";

    public const string ShotTen = "#a8141b";

    public const string TargetCenter = "#012e3b";

    public const string TargetFace = "#c9d6da";

    public const string TargetRing = "#55707a";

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
