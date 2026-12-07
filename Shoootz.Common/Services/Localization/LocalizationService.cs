using System;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace Shoootz.Common.Services.Localization;

public class LocalizationService(string resourceBaseName, Assembly resourceAssembly) : ILocalizationService
{
    private readonly ResourceManager _resourceManager = new(resourceBaseName, resourceAssembly);

    public event EventHandler? LanguageChanged;

    public static ILocalizationService Instance { get; private set; } = null!;

    public CultureInfo CurrentCulture { get; private set; } = CultureInfo.CurrentUICulture;

    public string this[string key] => _resourceManager.GetString(key, CurrentCulture) ?? key;

    public static void Register(ILocalizationService instance)
    {
        Instance = instance;
    }

    public void SetLanguage(string cultureCode)
    {
        CurrentCulture = new CultureInfo(cultureCode);
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }
}
