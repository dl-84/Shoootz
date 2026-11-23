using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Options;
using Shoootz.Common.Models.Language;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.Services.Settings;

namespace Shoootz.Common.ViewModels.Settings;

/// <inheritdoc/>
public partial class LanguageCardViewModel<TSettings> : ViewModelBase
    where TSettings : ILanguageSettings
{
    private readonly ILocalizationService _localizationService;

    private readonly ISettingsWriter<TSettings> _settingsWriter;

    private TSettings _settings;

    public LanguageCardViewModel(
        ILanguageService languageService,
        ILocalizationService localizationService,
        IOptionsMonitor<TSettings> settings,
        ISettingsWriter<TSettings> settingsWriter
    )
    {
        _localizationService = localizationService;
        _settings = settings.CurrentValue;
        _settingsWriter = settingsWriter;

        LanguageOptions = languageService.GetAvailableLanguages();
        SelectedLanguageOption = GetLanguage(_settings.CurrentLanguageCode);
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
        if (value is null || value.CultureInfo.TwoLetterISOLanguageName == _settings.CurrentLanguageCode)
        {
            return;
        }

        _settings.CurrentLanguageCode = value.CultureInfo.TwoLetterISOLanguageName;
        _settingsWriter.Save(_settings);
        _localizationService.SetLanguage(value.CultureInfo.TwoLetterISOLanguageName);
    }
}
