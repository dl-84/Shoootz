using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Controls.LicenseView.Models;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using SettingsStore;
using SettingsStore.Types;
using Shoootz.Common;
using Shoootz.Common.Services.Graphics;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.License;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Settings;
using Shoootz.Models.Settings.Database;
using Shoootz.Models.Settings.Incoming;
using Shoootz.Services.Data;
using Shoootz.Services.Parser;
using Shoootz.Services.Receiver;
using Shoootz.Services.ResultSheets;
using Shoootz.Services.ShotIntegrity;
using Shoootz.Services.Store;
using Shoootz.Store;
using Shoootz.Store.Extensions;
using Shoootz.Store.Services;
using Shoootz.ViewModels;
using Shoootz.ViewModels.Data.Clubs;
using Shoootz.ViewModels.Data.Shooters;
using Shoootz.ViewModels.Data.Shots;
using Shoootz.ViewModels.Evaluation.ShooterResult;
using Shoootz.ViewModels.Info;
using Shoootz.ViewModels.Settings;
using Shoootz.Views;

namespace Shoootz;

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
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
        RegisterSheetFont("Inter-Regular.ttf");
        RegisterSheetFont("Inter-Bold.ttf");
        IServiceProvider serviceProvider = InitServiceProvider();
        InitLocalization(serviceProvider);
        MainWindowViewModel mainWindowViewModel = serviceProvider.GetRequiredService<MainWindowViewModel>();
        Receiver receiver = _settingsStore.Current.Receiver;

        if (_errors.Count > 0)
        {
            mainWindowViewModel.RedirectToSettingsError(_errors, _rawSettings);
        }
        else
        {
            _ = mainWindowViewModel.CheckDbConnectionAsync();

            if (receiver.AutoConnect)
            {
                serviceProvider.GetRequiredService<IDataProcessor>().Start();
                _ = serviceProvider.GetRequiredKeyedService<IReceiverService>(receiver.Type).ConnectAsync();
            }
        }

        InitMainWindow(new MainWindow { DataContext = mainWindowViewModel });

        base.OnFrameworkInitializationCompleted();
    }

    private static void InitSingletons(ServiceCollection services)
    {
        services.AddSingleton<IConnectionTester, ConnectionTester>();
        services.AddSingleton<IDataProcessor, DataProcessor>();
        services.AddSingleton<IGraphicsService, GraphicsService>();
        services.AddSingleton<ILanguageService, LanguageService>();
        services.AddSingleton<ILicenseService>(serviceProvider => new LicenseService(typeof(App).Assembly, () =>
            [
                new PackageModel
                {
                    Copyright = LicenseService.Copyright,
                    LicenseType = LicenseService.LicenseType,
                    Name = serviceProvider.GetRequiredService<ILocalizationService>()["Database"],
                    Version = serviceProvider.GetRequiredService<IStoreService>().DbVersion,
                },
            ]
        ));
        services.AddSingleton<ILocalizationService>(_ => new LocalizationService(
            "Shoootz.Common.Resources.Lang.Messages",
            typeof(LocalizationService).Assembly
        ));
        services.AddSingleton<IResultSheetService, ResultSheetService>();
        services.AddSingleton<IShotChecksumService, ShotChecksumService>();
        services.AddSingleton<IShotDataParser, ShotDataParser>();
        services.AddKeyedSingleton<IReceiverService, TcpReceiverService>(ReceiverType.Tcp);
        services.AddKeyedSingleton<IReceiverService, UdpReceiverService>(ReceiverType.Udp);
        services.AddSingleton<MainWindowViewModel>();
    }

    private static void InitTransient(ServiceCollection services)
    {
        services.AddTransient<AboutViewModel>();
        services.AddTransient<AppSettingsViewModel>();
        services.AddTransient<ClubsViewModel>();
        services.AddTransient<ShooterResultViewModel>();
        services.AddTransient<GroupsViewModel>();
        services.AddTransient<MonitoringViewModel>();
        services.AddTransient<ShootersViewModel>();
        services.AddTransient<ShotsViewModel>();
    }

    private static void RegisterSheetFont(string fileName)
    {
        using Stream stream = AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/{fileName}"));
        FontManager.RegisterFontFromStream(stream);
    }

    private void InitContext(ServiceCollection serviceCollection)
    {
        serviceCollection.AddDbContextFactory<AppDbContext>(
            (_, options) =>
            {
                DatabaseConnection databaseConnection = _settingsStore.Current.DatabaseConnection;
                options.UseProvider(databaseConnection.Provider, databaseConnection.ConnectionString);
            }
        );

        serviceCollection.AddSingleton<IStoreService, StoreService>();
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

        InitContext(serviceCollection);

        return serviceCollection.BuildServiceProvider();
    }
}
