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
using Shoootz.Models.Shooter;
using Shoootz.Services.Store;

namespace Shoootz.ViewModels.Data.Shooters;

internal partial class ShootersViewModel(IStoreService storeService) : Services.ListFilterService<ShooterRowViewModel>
{
    private bool _isSelectingAll;

    public event Action<string>? ErrorOccurred;

    [ObservableProperty]
    public partial bool IsAllSelected { get; set; }

    public bool IsAnyShooterSelected => Shooters.Any(row => row.IsSelected);

    public bool IsExactlyOneShooterSelected => Shooters.Count(row => row.IsSelected) == 1;

    public AvaloniaList<ShooterRowViewModel> Shooters => Items;

    public async Task ExecuteAssignClubAsync(string clubName)
    {
        List<string> shooterIds = Shooters.Where(row => row.IsSelected).Select(row => row.Shooter.Id!).ToList();

        if (shooterIds.Count == 0)
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await storeService.AssignClubAsync(shooterIds, clubName);

        await result.Match(
            async _ => await LoadShootersAsync(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public async Task ExecuteDeleteSelectedShootersAsync(bool deleteShots)
    {
        List<string> shooterIds = Shooters.Where(row => row.IsSelected).Select(row => row.Shooter.Id!).ToList();

        if (shooterIds.Count == 0)
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await storeService.DeleteShootersAsync(shooterIds, deleteShots);

        await result.Match(
            async _ => await LoadShootersAsync(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public async Task<string?> ExecuteSaveShooterAsync(ShooterModel shooter, bool isNew)
    {
        if ((!isNew && string.IsNullOrWhiteSpace(shooter.Id)) || string.IsNullOrWhiteSpace(shooter.Lastname))
        {
            return null;
        }

        Result<Unit, StoreSaveErrorModel> result = await storeService.SaveShooterAsync(shooter, isNew);

        string? errorMessage = result.Match<string?>(_ => null, error => error.Value.Message);

        if (errorMessage is null)
        {
            await LoadShootersAsync();
        }

        return errorMessage;
    }

    public async Task<List<string>> GetClubNamesAsync()
    {
        Result<List<ClubModel>, StoreReadErrorModel> result = await storeService.GetClubsAsync();

        return result.Match(
            clubs => clubs.Select(club => club.Name).ToList(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return [];
            }
        );
    }

    public ShooterModel? GetSelectedShooter()
    {
        return Shooters.SingleOrDefault(row => row.IsSelected)?.Shooter;
    }

    public async Task LoadShootersAsync()
    {
        Result<List<ShooterModel>, StoreReadErrorModel> result = await storeService.GetShootersAsync();

        result.Match(
            shooters =>
            {
                List<ShooterRowViewModel> rows = shooters.Select(shooter => new ShooterRowViewModel(shooter)).ToList();

                foreach (ShooterRowViewModel row in rows)
                {
                    row.PropertyChanged += OnRowPropertyChanged;
                }

                SetItems(rows);
                IsAllSelected = false;
            },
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
            || Extensions
                .EnumConverter.ToDisplayText(shooter.Gender)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    protected override void OnSearchApplied() => ClearSelection();

    private void ClearSelection()
    {
        _isSelectingAll = true;

        foreach (ShooterRowViewModel row in AllItems)
        {
            row.IsSelected = false;
        }

        _isSelectingAll = false;
        IsAllSelected = false;
        NotifySelectionChanged();
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAnyShooterSelected));
        OnPropertyChanged(nameof(IsExactlyOneShooterSelected));
    }

    partial void OnIsAllSelectedChanged(bool value)
    {
        _isSelectingAll = true;

        foreach (ShooterRowViewModel row in Shooters)
        {
            row.IsSelected = value;
        }

        _isSelectingAll = false;
        NotifySelectionChanged();
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShooterRowViewModel.IsSelected) && !_isSelectingAll)
        {
            NotifySelectionChanged();
        }
    }
}
