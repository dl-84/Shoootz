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
using Shoootz.Models.Error;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.Store;
using Shoootz.ViewModels.Services;

namespace Shoootz.ViewModels.Competition;

internal partial class ShotsViewModel : ListFilterService<ShotRowViewModel>
{
    private readonly IStoreService _storeService;

    private bool _isSelectingAll;

    public ShotsViewModel(IStoreService storeService)
    {
        _storeService = storeService;

        PropertyChanged += OnOwnPropertyChanged;

        _ = ExecuteRefreshAsync();
    }

    public event Action<string>? ErrorOccurred;

    public event Action<List<ShotIntegrityError>>? IntegrityIssuesFound;

    [ObservableProperty]
    public partial bool IsAllSelected { get; set; }

    public bool IsAnyShotSelected => Shots.Any(row => row.IsSelected);

    public bool IsExactlyOneShotSelected => Shots.Count(row => row.IsSelected) == 1;

    public AvaloniaList<ShotRowViewModel> Shots => Items;

    public async Task ExecuteDeleteSelectedShotsAsync()
    {
        List<int> ids = Shots.Where(row => row.IsSelected).Select(row => row.Shot.Id).ToList();

        if (ids.Count == 0)
        {
            return;
        }

        Result<Unit, StoreSaveErrorModel> result = await _storeService.DeleteShotsAsync(ids);

        await result.Match(
            async _ => await LoadShotsAsync(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public async Task ExecuteEditShotAsync(ShotModel shot)
    {
        Result<Unit, StoreSaveErrorModel> result = await _storeService.EditShotAsync(shot);

        await result.Match(
            async _ => await LoadShotsAsync(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public async Task ExecuteRefreshAsync()
    {
        if (await LoadShotsAsync())
        {
            await VerifyShotIntegrityAsync();
        }
    }

    public async Task ExecuteSaveManualShotsAsync(List<ShotModel> shots)
    {
        Result<Unit, StoreSaveErrorModel> result = await _storeService.SaveManualShotsAsync(shots);

        await result.Match(
            async _ => await LoadShotsAsync(),
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return Task.CompletedTask;
            }
        );
    }

    public ShotModel? GetSelectedShot()
    {
        return Shots.SingleOrDefault(row => row.IsSelected)?.Shot;
    }

    public async Task<List<ShooterModel>> GetShootersAsync()
    {
        Result<List<ShooterModel>, StoreReadErrorModel> result = await _storeService.GetShootersAsync();

        return result.Match(
            shooters => shooters,
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return [];
            }
        );
    }

    protected override bool Matches(ShotRowViewModel item, string searchText)
    {
        ShotModel shot = item.Shot;

        return (shot.Shooter?.Firstname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (shot.Shooter?.Lastname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (shot.DiscType?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || shot.DecValue.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || shot.ShotDateTime.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    partial void OnIsAllSelectedChanged(bool value)
    {
        // Notify once after the loop instead of once per row, every notification scans all rows.
        _isSelectingAll = true;

        foreach (ShotRowViewModel row in Shots)
        {
            row.IsSelected = value;
        }

        _isSelectingAll = false;
        NotifySelectionChanged();
    }

    private async Task<bool> LoadShotsAsync()
    {
        Result<List<ShotModel>, StoreReadErrorModel> result = await _storeService.GetShotsAsync();

        return result.Match(
            shots =>
            {
                List<ShotRowViewModel> rows = shots.Select(shot => new ShotRowViewModel(shot)).ToList();

                foreach (ShotRowViewModel row in rows)
                {
                    row.PropertyChanged += OnRowPropertyChanged;
                }

                SetItems(rows);
                IsAllSelected = false;
                return true;
            },
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return false;
            }
        );
    }

    private void ClearSelection()
    {
        _isSelectingAll = true;

        foreach (ShotRowViewModel row in AllItems)
        {
            row.IsSelected = false;
        }

        _isSelectingAll = false;
        IsAllSelected = false;
        NotifySelectionChanged();
    }

    private void OnOwnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SearchText))
        {
            ClearSelection();
        }
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAnyShotSelected));
        OnPropertyChanged(nameof(IsExactlyOneShotSelected));
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShotRowViewModel.IsSelected) && !_isSelectingAll)
        {
            NotifySelectionChanged();
        }
    }

    private async Task VerifyShotIntegrityAsync()
    {
        Result<List<ShotIntegrityError>, StoreReadErrorModel> result = await _storeService.VerifyShotIntegrityAsync();

        result.Match(
            issues =>
            {
                if (issues.Count > 0)
                {
                    IntegrityIssuesFound?.Invoke(issues);
                }
            },
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
    }
}
