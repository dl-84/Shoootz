using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Controls.Icons;
using Controls.LicenseView.Models;
using Shoootz.Common.Constants;

namespace Shoootz.Common.Services.License;

public class LicenseService(Assembly assembly, Func<IEnumerable<PackageModel>>? additionalAppPackages = null)
    : ILicenseService
{
    public const string Copyright = "© 2026 Daniel Lindner";

    public const string LicenseType = "MIT";

    private const string LicensesFileName = "licenses.json";

    private static readonly HashSet<string> _excludedPackages = ["AvaloniaUI.DiagnosticsSupport", "StyleCop.Analyzers"];

    private static readonly Dictionary<string, string> _licenseTypeOverrides = new()
    {
        ["QuestPDF"] = "Community License",
    };

    private readonly Lazy<string> _licenseContent = new(() =>
    {
        using (Stream stream = assembly.GetManifestResourceStream($"{assembly.GetName().Name!}.LICENSE")!)
        {
            using (StreamReader reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }
    });

    private readonly Lazy<List<PackageModel>> _thirdPartyPackages = new(() => LoadThirdPartyPackages(assembly));

    public List<PackageModel> GetAppPackages()
    {
        List<PackageModel> packages =
        [
            new()
            {
                Copyright = Copyright,
                LicenseContent = _licenseContent.Value,
                LicenseType = LicenseType,
                Name = assembly.GetName().Name!,
                PackageUrl = "https://github.com/dl-84/Shoootz",
                Version = assembly.GetName().Version?.ToString(3) ?? PlaceholderTexts.NotAvailable,
            },
        ];

        if (additionalAppPackages is not null)
        {
            packages.AddRange(additionalAppPackages());
        }

        return packages;
    }

    public List<PackageModel> GetThirdPartyPackages()
    {
        return _thirdPartyPackages.Value;
    }

    private static List<PackageModel> LoadThirdPartyPackages(Assembly assembly)
    {
        // Lucide is no NuGet package, so the generated licenses.json does not contain it.
        List<PackageModel> packages =
        [
            new()
            {
                Copyright = "Copyright (c) 2026 Lucide Icons and Contributors",
                LicenseContent = Icons.LicenseContent,
                LicenseType = Icons.LicenseType,
                Name = "Lucide",
                PackageUrl = "https://lucide.dev",
                Version = Icons.LucideVersion,
            },
        ];

        // The Inter license text is embedded in Shoootz only, so the Bridge must not list it.
        if (assembly.GetName().Name == "Shoootz")
        {
            using (Stream stream = assembly.GetManifestResourceStream("Shoootz.Fonts.Inter-OFL.txt")!)
            {
                using (StreamReader reader = new StreamReader(stream))
                {
                    packages.Add(
                        new PackageModel
                        {
                            Copyright = "Copyright (c) 2016 The Inter Project Authors (https://github.com/rsms/inter)",
                            LicenseContent = reader.ReadToEnd(),
                            LicenseType = "SIL Open Font License 1.1",
                            Name = "Inter",
                            PackageUrl = "https://rsms.me/inter",
                            Version = "3.019",
                        }
                    );
                }
            }
        }

        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(LicensesFileName));

        if (resourceName is not null)
        {
            using (Stream stream = assembly.GetManifestResourceStream(resourceName)!)
            {
                List<PackageModel>? generatedPackages = JsonSerializer.Deserialize<List<PackageModel>>(stream);
                packages.AddRange(
                    generatedPackages
                        ?.Where(package => !_excludedPackages.Contains(package.Name))
                        .Select(package =>
                        {
                            if (_licenseTypeOverrides.TryGetValue(package.Name, out string? licenseType))
                            {
                                package.LicenseType = licenseType;
                            }

                            return package;
                        })
                        ?? []
                );
            }
        }

        return [.. packages.OrderBy(package => package.Name, StringComparer.Ordinal)];
    }
}
