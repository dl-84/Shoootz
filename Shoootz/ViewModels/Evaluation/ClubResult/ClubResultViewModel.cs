using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Result;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Club;
using Shoootz.Models.Error;
using Shoootz.Models.ResultSheets;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Data.Clubs;

namespace Shoootz.ViewModels.Evaluation.ClubResult;

internal partial class ClubResultViewModel(IResultSheetService resultSheetService, IStoreService storeService)
    : Services.ListFilterService<ClubRowViewModel>
{
    public event Action<string>? ErrorOccurred;

    public AvaloniaList<ClubRowViewModel> Clubs => Items;

    [ObservableProperty]
    public partial ClubRowViewModel? SelectedRow { get; set; }

    public async Task<ResultSheetDocumentModel?> CreateResultDocumentAsync(ClubModel club, IEnumerable<ShotModel> shots)
    {
        try
        {
            ResultSheetDocumentModel? file = await resultSheetService.CreateClubResultSheetAsync(club.Name, shots);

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

    public async Task<List<ShotModel>?> GetShotsForClubAsync(int clubId)
    {
        Result<List<ShotModel>, StoreReadErrorModel> result = await storeService.GetShotsForClubAsync(clubId);

        return result.Match<List<ShotModel>?>(
            shots => shots,
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return null;
            }
        );
    }

    public async Task LoadClubsAsync()
    {
        Result<List<ClubModel>, StoreReadErrorModel> result = await TrackLoadingAsync(storeService.GetClubsAsync());

        result.Match(
            clubs => SetItems(clubs.Where(club => club.ShotCount > 0).Select(club => new ClubRowViewModel(club))),
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
    }

    protected override bool Matches(ClubRowViewModel item, string searchText)
    {
        return item.Club.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || (item.Club.Number?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false);
    }
}
