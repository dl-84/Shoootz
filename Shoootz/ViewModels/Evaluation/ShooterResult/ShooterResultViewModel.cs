using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Result;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Extensions;
using Shoootz.Models.Error;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Data.Shooters;

namespace Shoootz.ViewModels.Evaluation.ShooterResult;

internal partial class ShooterResultViewModel : Services.ListFilterService<ShooterRowViewModel>
{
    private readonly IResultSheetService _resultSheetService;

    private readonly IStoreService _storeService;

    public ShooterResultViewModel(IResultSheetService resultSheetService, IStoreService storeService)
    {
        _resultSheetService = resultSheetService;
        _storeService = storeService;
        _ = LoadShootersAsync();
    }

    public event Action<string>? ErrorOccurred;

    [ObservableProperty]
    public partial ShooterRowViewModel? SelectedRow { get; set; }

    public AvaloniaList<ShooterRowViewModel> Shooters => Items;

    public async Task<List<ShotModel>?> GetShotsForShooterAsync(string shooterId)
    {
        Result<List<ShotModel>, StoreReadErrorModel> result = await _storeService.GetShotsForShooterAsync(shooterId);

        return result.Match<List<ShotModel>?>(
            shots => shots,
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return null;
            }
        );
    }

    public async Task OpenResultSheetAsync(ShooterModel shooter, IEnumerable<ShotModel> shots)
    {
        try
        {
            byte[]? document = await _resultSheetService.CreateShooterResultSheetAsync(shooter, shots);

            if (document is null)
            {
                ErrorOccurred?.Invoke(LocalizationService.Instance[nameof(Messages.ResultSheetNoValidShots)]);
                return;
            }

            DeleteOldResultSheets();
            string path = Path.Combine(Path.GetTempPath(), $"Shoootz_{Guid.NewGuid():N}.pdf");
            await File.WriteAllBytesAsync(path, document);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            ErrorOccurred?.Invoke(exception.Message);
        }
    }

    protected override bool Matches(ShooterRowViewModel item, string searchText)
    {
        ShooterModel shooter = item.Shooter;

        return (shooter.Lastname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (shooter.Firstname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (shooter.Club?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || shooter
                .Birthyear.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || EnumConverter.ToDisplayText(shooter.Gender).Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    private static void DeleteOldResultSheets()
    {
        foreach (string path in Directory.EnumerateFiles(Path.GetTempPath(), "Shoootz_*.pdf"))
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private async Task LoadShootersAsync()
    {
        Result<List<ShooterModel>, StoreReadErrorModel> result = await _storeService.GetShootersAsync();

        result.Match(
            shooters =>
                SetItems(
                    shooters.Where(shooter => shooter.ShotCount > 0).Select(shooter => new ShooterRowViewModel(shooter))
                ),
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
    }
}
