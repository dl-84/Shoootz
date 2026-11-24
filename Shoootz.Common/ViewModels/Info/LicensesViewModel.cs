using Shoootz.Common.Services.License;
using Shoootz.Common.Services.Localization;

namespace Shoootz.Common.ViewModels.Info;

public class LicensesViewModel(ILicenseService licenseService, ILocalizationService localizationService)
    : InfoViewModelBase(localizationService, licenseService.GetThirdPartyPackages()) { }
