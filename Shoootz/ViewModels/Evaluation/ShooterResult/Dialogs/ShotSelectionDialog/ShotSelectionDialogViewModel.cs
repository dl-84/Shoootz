using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Shot;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDetailDialog;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

internal class ShotSelectionDialogViewModel : ObservableObject
{
    private bool _isSelectingAll;

    public ShotSelectionDialogViewModel(IEnumerable<ShotModel> shots)
    {
        Days = shots
            .GroupBy(shot => shot.ShotDateTime.Date)
            .OrderByDescending(day => day.Key)
            .Select(day => new ShotDayRowViewModel(day.Key, day.ToList()))
            .ToList();

        if (Days.Count > 0)
        {
            Days[0].IsSelected = true;
        }

        foreach (ShotDayRowViewModel day in Days)
        {
            day.PropertyChanged += OnDayPropertyChanged;
        }
    }

    public IReadOnlyList<ShotDayRowViewModel> Days { get; }

    public bool? IsAllSelected
    {
        get => GetAllSelectedState();
        set => SetAllSelected(value);
    }

    public bool IsAnyDaySelected => Days.Any(day => day.IsSelected);

    public bool IsAnyShotSelected => Days.Any(day => day.IsSelected && day.IsAnyShotSelected);

    public IReadOnlyList<ShotPageViewModel> SelectedPages =>
        Days.Where(day => day.IsSelected).SelectMany(day => day.Pages).ToList();

    private bool? GetAllSelectedState()
    {
        if (Days.Count > 0 && Days.All(day => day.IsSelected))
        {
            return true;
        }

        return IsAnyDaySelected ? null : false;
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAllSelected));
        OnPropertyChanged(nameof(IsAnyDaySelected));
        OnPropertyChanged(nameof(IsAnyShotSelected));
    }

    private void OnDayPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_isSelectingAll)
        {
            NotifySelectionChanged();
        }
    }

    private void SetAllSelected(bool? value)
    {
        if (value is not { } isSelected)
        {
            return;
        }

        _isSelectingAll = true;

        foreach (ShotDayRowViewModel day in Days)
        {
            day.IsSelected = isSelected;
        }

        _isSelectingAll = false;
        NotifySelectionChanged();
    }
}
