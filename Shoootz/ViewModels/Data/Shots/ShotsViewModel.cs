using System;
using System.Collections.Generic;
using System.ComponentModel;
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

namespace Shoootz.ViewModels.Data.Shots;

internal partial class ShotsViewModel(IStoreService storeService) : ListFilterService<ShotRowViewModel>
{
    private bool _isSelectingAll;

    public event Action<string>? ErrorOccurred;

    public event Action<List<ShotIntegrityError>>? IntegrityIssuesFound;

    [ObservableProperty]
    public partial bool IsAllSelected { get; set; }

    public bool IsAnyShotSelected => Shots.Any(row => row.IsSelected);

    public AvaloniaList<ShotRowViewModel> Shots => Items;

    public async Task ExecuteDeleteSelectedShotsAsync()
    {
        List<int> ids = Shots.Where(row => row.IsSelected).Select(row => row.Shot.Id).ToList();

        if (ids.Count == 0)
        {
            return;
        }

        await ReloadOrReportAsync(await storeService.DeleteShotsAsync(ids));
    }

    public async Task<string?> ExecuteEditShotsAsync(List<ShotModel> shots)
    {
        if (shots.Count == 0)
        {
            return null;
        }

        Result<Unit, StoreSaveErrorModel> result = await storeService.EditShotsAsync(shots);

        string? errorMessage = result.Match<string?>(_ => null, error => error.Value.Message);

        if (errorMessage is null)
        {
            await LoadShotsAsync();
        }

        return errorMessage;
    }

    public async Task ExecuteRefreshAsync()
    {
        Result<VerifiedShotsModel, StoreReadErrorModel> result = await TrackLoadingAsync(
            storeService.GetVerifiedShotsAsync()
        );

        result.Match(
            verifiedShots =>
            {
                ShowShots(verifiedShots.Shots);

                if (verifiedShots.Issues.Count > 0)
                {
                    IntegrityIssuesFound?.Invoke(verifiedShots.Issues);
                }
            },
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
    }

    public async Task<string?> ExecuteSaveManualShotsAsync(List<ShotModel> shots)
    {
        Result<Unit, StoreSaveErrorModel> result = await storeService.SaveManualShotsAsync(shots);

        string? errorMessage = result.Match<string?>(_ => null, error => error.Value.Message);

        if (errorMessage is null)
        {
            await LoadShotsAsync();
        }

        return errorMessage;
    }

    public async Task<List<CompetitionModel>> GetCompetitionsAsync()
    {
        Result<List<CompetitionModel>, StoreReadErrorModel> result = await storeService.GetCompetitionsAsync();

        return result.Match(
            competitions => competitions,
            error =>
            {
                ErrorOccurred?.Invoke(error.Value.Message);
                return [];
            }
        );
    }

    public List<ShotModel> GetSelectedShots()
    {
        return Shots.Where(row => row.IsSelected).Select(row => row.Shot).ToList();
    }

    public async Task<List<ShooterModel>> GetShootersAsync()
    {
        Result<List<ShooterModel>, StoreReadErrorModel> result = await storeService.GetShootersAsync();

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
            || (shot.WeaponType?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (item.CompetitionName?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || shot.DecValueText.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || shot.ShotDateTimeText.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    protected override void OnSearchApplied() => ClearSelection();

    partial void OnIsAllSelectedChanged(bool value)
    {
        _isSelectingAll = true;

        foreach (ShotRowViewModel row in Shots)
        {
            row.IsSelected = value;
        }

        _isSelectingAll = false;
        NotifySelectionChanged();
    }

    private async Task LoadShotsAsync()
    {
        Result<List<ShotModel>, StoreReadErrorModel> result = await TrackLoadingAsync(storeService.GetShotsAsync());

        result.Match(ShowShots, error => ErrorOccurred?.Invoke(error.Value.Message));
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

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAnyShotSelected));
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShotRowViewModel.IsSelected) && !_isSelectingAll)
        {
            NotifySelectionChanged();
        }
    }

    private async Task ReloadOrReportAsync(Result<Unit, StoreSaveErrorModel> result)
    {
        string? errorMessage = result.Match<string?>(_ => null, error => error.Value.Message);

        if (errorMessage is not null)
        {
            ErrorOccurred?.Invoke(errorMessage);
            return;
        }

        await LoadShotsAsync();
    }

    private void ShowShots(List<ShotModel> shots)
    {
        List<ShotRowViewModel> rows = shots.Select(shot => new ShotRowViewModel(shot)).ToList();

        foreach (ShotRowViewModel row in rows)
        {
            row.PropertyChanged += OnRowPropertyChanged;
        }

        SetItems(rows);
        IsAllSelected = false;
        NotifySelectionChanged();
    }
}
