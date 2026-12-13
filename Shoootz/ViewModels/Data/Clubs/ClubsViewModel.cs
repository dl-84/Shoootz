using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Result;
using Result.Types;
using Shoootz.Models.Club;
using Shoootz.Models.Error;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Services;

namespace Shoootz.ViewModels.Data.Clubs;

internal partial class ClubsViewModel(IStoreService storeService) : ListFilterService<ClubRowViewModel>
{
    private bool _isSelectingAll;

    public event Action<string>? ErrorOccurred;

    public AvaloniaList<ClubRowViewModel> Clubs => Items;

    [ObservableProperty]
    public partial bool IsAllSelected { get; set; }

    public bool IsAnyClubSelected => Clubs.Any(row => row.IsSelected);

    public bool IsExactlyOneClubSelected => Clubs.Count(row => row.IsSelected) == 1;

    public bool IsSelectionDeletable => Clubs.Where(row => row.IsSelected).All(row => row.Club.ShooterCount == 0);

    public async Task ExecuteCreateClubAsync(string name, string? number)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await storeService.SaveClubAsync(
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

    public async Task ExecuteDeleteSelectedClubsAsync()
    {
        List<int> clubIds = Clubs.Where(row => row.IsSelected).Select(row => row.Club.Id).ToList();

        if (clubIds.Count == 0)
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await storeService.DeleteClubsAsync(clubIds);

        await result.Match(
            async _ => await LoadClubsAsync(),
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

        Result<Unit, StoreSaveErrorModel> result = await storeService.SaveClubAsync(
            new ClubModel
            {
                Id = club.Id,
                Name = newName,
                Number = newNumber,
            }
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

    public ClubModel? GetSelectedClub()
    {
        return Clubs.SingleOrDefault(row => row.IsSelected)?.Club;
    }

    public async Task LoadClubsAsync()
    {
        Result<List<ClubModel>, StoreReadErrorModel> result = await storeService.GetClubsAsync();

        result.Match(
            clubs =>
            {
                List<ClubRowViewModel> rows = clubs.Select(club => new ClubRowViewModel(club)).ToList();

                foreach (ClubRowViewModel row in rows)
                {
                    row.PropertyChanged += OnRowPropertyChanged;
                }

                SetItems(rows);
                IsAllSelected = false;
            },
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
    }

    protected override bool Matches(ClubRowViewModel item, string searchText)
    {
        ClubModel club = item.Club;

        return club.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || (club.Number?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || club.ShooterCount.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    protected override void OnSearchApplied() => ClearSelection();

    private void ClearSelection()
    {
        _isSelectingAll = true;

        foreach (ClubRowViewModel row in AllItems)
        {
            row.IsSelected = false;
        }

        _isSelectingAll = false;
        IsAllSelected = false;
        NotifySelectionChanged();
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAnyClubSelected));
        OnPropertyChanged(nameof(IsExactlyOneClubSelected));
        OnPropertyChanged(nameof(IsSelectionDeletable));
    }

    partial void OnIsAllSelectedChanged(bool value)
    {
        _isSelectingAll = true;

        foreach (ClubRowViewModel row in Clubs)
        {
            row.IsSelected = value;
        }

        _isSelectingAll = false;
        NotifySelectionChanged();
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ClubRowViewModel.IsSelected) && !_isSelectingAll)
        {
            NotifySelectionChanged();
        }
    }
}
