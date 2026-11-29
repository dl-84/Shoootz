using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Result;
using Result.Types;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Club;
using Shoootz.Models.Error;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Services;

namespace Shoootz.ViewModels.Competition;

internal partial class ClubsViewModel : ListFilterService<ClubModel>
{
    private readonly IStoreService _storeService;

    public ClubsViewModel(IStoreService storeService)
    {
        _storeService = storeService;

        _ = LoadClubsAsync();
    }

    public event Action<string>? ErrorOccurred;

    public AvaloniaList<ClubModel> Clubs => Items;

    public bool IsClubSelected => SelectedClub is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsClubSelected))]
    public partial ClubModel? SelectedClub { get; set; }

    public async Task ExecuteCreateClubAsync(string name, string? number)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await _storeService.SaveClubAsync(
            new ClubModel { Name = name, Number = number }
        );

        await result.Match(
            async _ => await LoadClubsAsync(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public async Task ExecuteDeleteClubAsync(ClubModel club)
    {
        if (club.ShooterCount > 0)
        {
            ErrorOccurred?.Invoke(LocalizationService.Instance[nameof(Messages.ClubHasShootersMessage)]);
            return;
        }

        Result<bool, StoreReadErrorModel> hasShootersResult = await _storeService.ClubHasShootersAsync(club.Id);

        await hasShootersResult.Match(
            async hasShooters =>
            {
                if (hasShooters)
                {
                    ErrorOccurred?.Invoke(LocalizationService.Instance[nameof(Messages.ClubHasShootersMessage)]);
                    return;
                }

                Result<Unit, StoreSaveErrorModel> result = await _storeService.DeleteClubAsync(club.Id);

                await result.Match(
                    async _ =>
                    {
                        SelectedClub = null;
                        await LoadClubsAsync();
                    },
                    error =>
                    {
                        ErrorOccurred?.Invoke(error.Value.Message);
                        return Task.CompletedTask;
                    }
                );
            },
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public async Task ExecuteRenameClubAsync(ClubModel club, string newName, string? newNumber)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return;
        }

        if (newName == club.Name && newNumber == club.Number)
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await _storeService.SaveClubAsync(
            new ClubModel
            {
                Id = club.Id,
                Name = newName,
                Number = newNumber,
            }
        );

        await result.Match(
            async _ =>
            {
                await LoadClubsAsync();
                SelectedClub = null;
            },
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    protected override bool Matches(ClubModel item, string searchText)
    {
        return item.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || item.ShooterCount.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    private async Task LoadClubsAsync()
    {
        Result<List<ClubModel>, StoreReadErrorModel> result = await _storeService.GetClubsAsync();

        result.Match(SetItems, error => ErrorOccurred?.Invoke(error.Value.Message));
    }
}
