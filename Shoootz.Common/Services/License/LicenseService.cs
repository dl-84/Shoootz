using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Controls.Icons;
using Controls.LicenseView.Models;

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
            new(
                assembly.GetName().Name!,
                assembly.GetName().Version?.ToString(3) ?? "n/a",
                LicenseType,
                null,
                _licenseContent.Value,
                Copyright,
                "https://github.com/dl-84/Shoootz"
            ),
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
            new(
                "Lucide",
                Icons.LucideVersion,
                Icons.LicenseType,
                null,
                Icons.LicenseContent,
                "Copyright (c) 2026 Lucide Icons and Contributors",
                "https://lucide.dev"
            ),
        ];

        // Lato is embedded in Shoootz only, so the Bridge must not list it.
        if (assembly.GetName().Name == "Shoootz")
        {
            using (Stream stream = assembly.GetManifestResourceStream("Shoootz.Fonts.Lato-OFL.txt")!)
            {
                using (StreamReader reader = new StreamReader(stream))
                {
                    packages.Add(
                        new PackageModel(
                            "Lato",
                            "2.015",
                            "SIL Open Font License 1.1",
                            null,
                            reader.ReadToEnd(),
                            "Copyright (c) 2010-2014 by tyPoland Lukasz Dziedzic (team@latofonts.com) with Reserved Font Name \"Lato\"",
                            "https://www.latofonts.com"
                        )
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
                            _licenseTypeOverrides.TryGetValue(package.Name, out string? licenseType)
                                ? package with
                                {
                                    LicenseType = licenseType,
                                }
                                : package
                        )
                        ?? []
                );
            }
        }

        return [.. packages.OrderBy(package => package.Name, StringComparer.Ordinal)];
    }
}
