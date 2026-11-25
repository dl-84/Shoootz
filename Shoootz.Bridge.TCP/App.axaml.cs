using System;
using System.Collections.Generic;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using SettingsStore;
using SettingsStore.Types;
using Shoootz.Bridge.TCP.Models.Settings;
using Shoootz.Bridge.TCP.Services.Bridge;
using Shoootz.Bridge.TCP.ViewModels;
using Shoootz.Bridge.TCP.ViewModels.General;
using Shoootz.Bridge.TCP.ViewModels.Info;
using Shoootz.Bridge.TCP.ViewModels.Settings;
using Shoootz.Bridge.TCP.Views;
using Shoootz.Common;
using Shoootz.Common.Services.Graphics;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.License;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Info;

namespace Shoootz.Bridge.TCP;

public class App : AppBase
{
    private readonly SettingsStore<SettingsModel> _settingsStore = new();

    private List<SettingsError> _errors = [];

    private string _rawSettings = string.Empty;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        IServiceProvider serviceProvider = InitServiceProvider();
        InitLocalization(serviceProvider);
        MainWindowViewModel mainWindowViewModel = serviceProvider.GetRequiredService<MainWindowViewModel>();

        if (_errors.Count > 0)
        {
            mainWindowViewModel.RedirectToSettingsError(_errors, _rawSettings);
        }
        else if (_settingsStore.Current.AutoConnect)
        {
            serviceProvider.GetRequiredService<IBridgeService>().Start();
        }

        InitMainWindow(new MainWindow { DataContext = mainWindowViewModel });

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
        services.AddSingleton<MainWindowViewModel>();
    }

    private static void InitTransient(ServiceCollection services)
    {
        services.AddTransient<AboutViewModel>();
        services.AddTransient<AppSettingsViewModel>();
        services.AddTransient<GeneralViewModel>();
        services.AddTransient<LicensesViewModel>();
    }

    private void InitLocalization(IServiceProvider serviceProvider)
    {
        ILocalizationService localizationService = serviceProvider.GetRequiredService<ILocalizationService>();
        LocalizationService.Register(localizationService);
        localizationService.SetLanguage(_settingsStore.Current.CurrentLanguageCode);
    }

    private ServiceProvider InitServiceProvider()
    {
        ServiceCollection serviceCollection = new ServiceCollection();

        _errors = _settingsStore.Load(out _rawSettings);
        serviceCollection.AddSingleton<ISettingsStore<SettingsModel>>(_settingsStore);

        InitSingletons(serviceCollection);
        InitTransient(serviceCollection);

        return serviceCollection.BuildServiceProvider();
    }
}
