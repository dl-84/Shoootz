using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Result;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Extensions;
using Shoootz.Models.Error;
using Shoootz.Models.ResultSheets;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Data.Shooters;

namespace Shoootz.ViewModels.Evaluation.ShooterResult;

internal partial class ShooterResultViewModel(IResultSheetService resultSheetService, IStoreService storeService)
    : Services.ListFilterService<ShooterRowViewModel>
{
    public event Action<string>? ErrorOccurred;

    [ObservableProperty]
    public partial ShooterRowViewModel? SelectedRow { get; set; }

    public AvaloniaList<ShooterRowViewModel> Shooters => Items;

    public async Task<List<ShotModel>?> GetShotsForShooterAsync(string shooterId)
    {
        Result<List<ShotModel>, StoreReadErrorModel> result = await storeService.GetShotsForShooterAsync(shooterId);

        return result.Match<List<ShotModel>?>(
            shots => shots,
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return null;
            }
        );
    }

    public async Task<ResultSheetDocumentModel?> CreateResultDocumentAsync(
        ShooterModel shooter,
        IEnumerable<ShotModel> shots
    )
    {
        try
        {
            ResultSheetDocumentModel? file = await resultSheetService.CreateShooterResultSheetAsync(shooter, shots);

            if (file is null)
            {
                ErrorOccurred?.Invoke(LocalizationService.Instance[nameof(Messages.ResultSheetNoValidShots)]);
            }

            return file;
        }
        catch (Exception exception)
        {
            ErrorOccurred?.Invoke(exception.Message);

            return null;
        }
    }

    public async Task LoadShootersAsync()
    {
        Result<List<ShooterModel>, StoreReadErrorModel> result = await storeService.GetShootersAsync();

        result.Match(
            shooters =>
                SetItems(
                    shooters.Where(shooter => shooter.ShotCount > 0).Select(shooter => new ShooterRowViewModel(shooter))
                ),
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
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
}
