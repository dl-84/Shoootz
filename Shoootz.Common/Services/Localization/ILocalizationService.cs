using System;
using System.Globalization;

namespace Shoootz.Common.Services.Localization;

public interface ILocalizationService
{
    event EventHandler? LanguageChanged;

    CultureInfo CurrentCulture { get; }

    string this[string key] { get; }

    void SetLanguage(string cultureCode);
}
