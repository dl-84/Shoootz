using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using SettingsStore;
using Shoootz.Common.Models.Language;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.Common.ViewModels.Settings;

/// <inheritdoc/>
public partial class LanguageCardViewModel<TSettings> : ViewModelBase
    where TSettings : ILanguageSettings
{
    private readonly ILocalizationService _localizationService;

    private readonly ISettingsStore<TSettings> _settingsStore;

    public LanguageCardViewModel(
        ILanguageService languageService,
        ILocalizationService localizationService,
        ISettingsStore<TSettings> settingsStore
    )
    {
        _localizationService = localizationService;
        _settingsStore = settingsStore;

        LanguageOptions = languageService.GetAvailableLanguages();
        SelectedLanguageOption = GetLanguage(_settingsStore.Current.CurrentLanguageCode);
    }

    public List<LanguageOptionModel> LanguageOptions { get; }

    [ObservableProperty]
    public partial LanguageOptionModel? SelectedLanguageOption { get; set; }

    private LanguageOptionModel GetLanguage(string cultureCode)
    {
        return LanguageOptions.FirstOrDefault(languageOption =>
            languageOption.CultureInfo.TwoLetterISOLanguageName == cultureCode
        ) ?? LanguageOptions[0];
    }

    partial void OnSelectedLanguageOptionChanged(LanguageOptionModel? value)
    {
        if (value is null || value.CultureInfo.TwoLetterISOLanguageName == _settingsStore.Current.CurrentLanguageCode)
        {
            return;
        }

        _settingsStore.Current.CurrentLanguageCode = value.CultureInfo.TwoLetterISOLanguageName;
        _settingsStore.Save();
        _localizationService.SetLanguage(value.CultureInfo.TwoLetterISOLanguageName);
    }
}
