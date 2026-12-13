using System;
using System.Collections.Generic;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Shoootz.Common.Constants;
using Shoootz.Common.Models.Language;

namespace Shoootz.Common.Services.Language;

public class LanguageService : ILanguageService
{
    private const string BasePathFlags = "avares://Shoootz.Common/Assets/Flags/";

    private readonly List<string> _availableLanguages = [LanguageCodes.German, LanguageCodes.English];

    public List<LanguageOptionModel> GetAvailableLanguages()
    {
        List<LanguageOptionModel> result = [];

        foreach (string language in _availableLanguages)
        {
            Bitmap flag = new(AssetLoader.Open(new Uri($"{BasePathFlags}{language}.png")));
            result.Add(new LanguageOptionModel(language, flag));
        }

        return result;
    }
}
