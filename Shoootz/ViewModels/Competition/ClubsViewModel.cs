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
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Club;
using Shoootz.Models.Error;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Services;

namespace Shoootz.ViewModels.Competition;

internal partial class ClubsViewModel : ListFilterService<ClubRowViewModel>
{
    private readonly IStoreService _storeService;

    private bool _isSelectingAll;

    public ClubsViewModel(IStoreService storeService)
    {
        _storeService = storeService;

        PropertyChanged += OnOwnPropertyChanged;

        _ = LoadClubsAsync();
    }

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

    public async Task ExecuteDeleteSelectedClubsAsync()
    {
        List<ClubModel> clubs = Clubs.Where(row => row.IsSelected).Select(row => row.Club).ToList();

        if (clubs.Count == 0)
        {
            return;
        }

        foreach (ClubModel club in clubs)
        {
            Result<Unit, StoreSaveErrorModel> result = await _storeService.DeleteClubAsync(club.Id);

            string? error = result.Match(_ => (string?)null, failure => failure.Value.Message);

            if (error is not null)
            {
                ErrorOccurred?.Invoke(error);
                break;
            }
        }

        await LoadClubsAsync();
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

    protected override bool Matches(ClubRowViewModel item, string searchText)
    {
        ClubModel club = item.Club;

        return club.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || (club.Number?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || club.ShooterCount.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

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

    private async Task LoadClubsAsync()
    {
        Result<List<ClubModel>, StoreReadErrorModel> result = await _storeService.GetClubsAsync();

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

    private void OnOwnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SearchText))
        {
            ClearSelection();
        }
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ClubRowViewModel.IsSelected) && !_isSelectingAll)
        {
            NotifySelectionChanged();
        }
    }
}
