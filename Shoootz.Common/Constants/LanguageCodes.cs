using System.Globalization;

namespace Shoootz.Common.Constants;

public static class LanguageCodes
{
    public const string English = "en";

    public const string German = "de";

    public static string SystemDefault =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == German ? German : English;
}
