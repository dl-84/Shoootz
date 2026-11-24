using System;
using System.Collections.Generic;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shoootz.Bridge.TCP.Models.Settings;
using Shoootz.Bridge.TCP.Services.Bridge;
using Shoootz.Bridge.TCP.ViewModels;
using Shoootz.Bridge.TCP.ViewModels.General;
using Shoootz.Bridge.TCP.ViewModels.Info;
using Shoootz.Bridge.TCP.ViewModels.Settings;
using Shoootz.Bridge.TCP.Views;
using Shoootz.Common;
using Shoootz.Common.Models.Language.Error;
using Shoootz.Common.Services.Graphics;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.License;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.Services.Settings;
using Shoootz.Common.ViewModels.Info;

namespace Shoootz.Bridge.TCP;

public class App : AppBase
{
    private readonly List<SettingsError> _errors = [];

    private IConfigurationRoot _configurationRoot = new ConfigurationRoot(new List<IConfigurationProvider>());

    private string _rawSettings = string.Empty;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        IServiceProvider serviceProvider = InitServiceProvider();
        SettingsModel? settingsModel = _configurationRoot.Get<SettingsModel>();

        InitLocalization(serviceProvider, settingsModel);

        MainWindowViewModel mainWindowViewModel = serviceProvider.GetRequiredService<MainWindowViewModel>();
        bool startMinimized = _errors.Count == 0 && settingsModel is { AutoConnect: true };

        if (_errors.Count > 0)
        {
            mainWindowViewModel.RedirectToSettingsError(_errors, _rawSettings);
        }
        else if (settingsModel is { AutoConnect: true })
        {
            serviceProvider.GetRequiredService<IBridgeService>().Start();
        }

        InitMainWindow(new MainWindow { DataContext = mainWindowViewModel }, startMinimized);

        base.OnFrameworkInitializationCompleted();
    }

    private static void InitSingletons(ServiceCollection services)
    {
        services.AddSingleton<IBridgeService, BridgeService>();
        services.AddSingleton<IGraphicsService, GraphicsService>();
        services.AddSingleton<ILanguageService, LanguageService>();
        services.AddSingleton<ILicenseService>(_ => new LicenseService(typeof(App).Assembly));
        services.AddSingleton<ILocalizationService>(_ => new LocalizationService(
            "Shoootz.Common.Resources.Lang.Messages",
            typeof(LocalizationService).Assembly
        ));
        services.AddSingleton<ISettingsWriter<SettingsModel>, SettingsWriter<SettingsModel>>();
        services.AddSingleton<MainWindowViewModel>();
    }

    private static void InitTransient(ServiceCollection services)
    {
        services.AddTransient<AboutViewModel>();
        services.AddTransient<AppSettingsViewModel>();
        services.AddTransient<GeneralViewModel>();
        services.AddTransient<LicensesViewModel>();
    }

    private static void InitLocalization(IServiceProvider serviceProvider, SettingsModel? settingsModel)
    {
        ILocalizationService localizationService = serviceProvider.GetRequiredService<ILocalizationService>();
        LocalizationService.Register(localizationService);
        localizationService.SetLanguage(settingsModel?.CurrentLanguageCode ?? "de");
    }

    private ServiceProvider InitServiceProvider()
    {
        ServiceCollection serviceCollection = new ServiceCollection();
        serviceCollection.AddOptions();

        _configurationRoot = SettingsLoader.Load<SettingsModel>(serviceCollection, _errors, out _rawSettings);
        InitSingletons(serviceCollection);
        InitTransient(serviceCollection);

        return serviceCollection.BuildServiceProvider();
    }
}
