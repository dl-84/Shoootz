using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shoootz.Common.Models.Language.Error;
using Shoootz.Common.Services.App;

namespace Shoootz.Common.Services.Settings;

public static class SettingsLoader
{
    public static IConfigurationRoot Load<TSettings>(
        IServiceCollection services,
        List<SettingsError> errors,
        out string settings
    )
        where TSettings : class, new()
    {
        if (!File.Exists(AppPath.SettingsFile))
        {
            new SettingsWriter<TSettings>().Save(new TSettings());
        }

        string settingsString = string.Empty;
        SettingsReader.Read.Match(value => settingsString = value, error => errors.Add(error.Value));
        settings = settingsString;

        IConfigurationRoot configurationRoot = new ConfigurationRoot(new List<IConfigurationProvider>());

        if (errors.Count > 0)
        {
            return configurationRoot;
        }

        SettingsValidation
            .Run(settings)
            .Match(
                value =>
                {
                    configurationRoot = new ConfigurationBuilder()
                        .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(value)))
                        .Build();

                    services.AddSingleton<IConfigurationRoot>(configurationRoot);
                    services.Configure<TSettings>(configurationRoot);
                },
                error => errors.AddRange(error.Value)
            );

        return configurationRoot;
    }
}
