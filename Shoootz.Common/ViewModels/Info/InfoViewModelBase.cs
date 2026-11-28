using System;
using System.Collections.Generic;
using Controls.LicenseView.Models;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.Common.ViewModels.Info;

public abstract class InfoViewModelBase : ViewModelBase, IDisposable
{
    private readonly ILocalizationService _localizationService;

    protected InfoViewModelBase(
        ILocalizationService localizationService,
        List<PackageModel> applicationPackages,
        List<PackageModel> thirdPartyPackages
    )
    {
        _localizationService = localizationService;
        ApplicationPackages = applicationPackages;
        ThirdPartyPackages = thirdPartyPackages;
        ApplicationHeader = localizationService[nameof(Messages.App)];
        ThirdPartyHeader = localizationService[nameof(Messages.ThirdParty)];
        localizationService.LanguageChanged += OnLanguageChanged;
    }

    public string ApplicationHeader { get; private set; }

    public List<PackageModel> ApplicationPackages { get; private set; }

    public string ThirdPartyHeader { get; private set; }

    public List<PackageModel> ThirdPartyPackages { get; }

    public void Dispose()
    {
        _localizationService.LanguageChanged -= OnLanguageChanged;
    }

    protected void SetApplicationPackages(List<PackageModel> packages)
    {
        ApplicationPackages = packages;
        OnPropertyChanged(nameof(ApplicationPackages));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        ApplicationHeader = _localizationService[nameof(Messages.App)];
        ThirdPartyHeader = _localizationService[nameof(Messages.ThirdParty)];
        OnPropertyChanged(nameof(ApplicationHeader));
        OnPropertyChanged(nameof(ThirdPartyHeader));
    }
}
