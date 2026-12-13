using System.Collections.Generic;
using Shoootz.Common.Constants;
using Shoootz.Common.Models.Language;
using Shoootz.Common.Services.Graphics;

namespace Shoootz.Common.Services.Language;

public class LanguageService(IGraphicsService graphicsService) : ILanguageService
{
    private readonly List<string> _availableLanguages = [LanguageCodes.German, LanguageCodes.English];

    public List<LanguageOptionModel> GetAvailableLanguages()
    {
        List<LanguageOptionModel> result = [];

        foreach (string language in _availableLanguages)
        {
            result.Add(new LanguageOptionModel(language, graphicsService.GetFlag(language)));
        }

        return result;
    }
}
