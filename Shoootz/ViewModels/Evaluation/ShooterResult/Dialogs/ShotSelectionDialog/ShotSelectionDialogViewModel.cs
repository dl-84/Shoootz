using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Shot;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDetailDialog;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

internal class ShotSelectionDialogViewModel : ObservableObject
{
    public ShotSelectionDialogViewModel(IEnumerable<ShotModel> shots)
    {
        Days = shots
            .GroupBy(shot => (shot.ShotDateTime.Date, shot.DiscType))
            .OrderByDescending(group => group.Key.Date)
            .ThenBy(group => group.Key.DiscType, StringComparer.Ordinal)
            .Select(group => new ShotDayRowViewModel(group.Key.Date, group.Key.DiscType, group.ToList()))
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

    public bool IsAnyDaySelected => Days.Any(day => day.IsSelected);

    public bool IsAnyShotSelected => Days.Any(day => day is { IsSelected: true, IsAnyShotSelected: true });

    public IReadOnlyList<ShotPageViewModel> SelectedPages =>
        Days.Where(day => day.IsSelected).SelectMany(day => day.Pages).ToList();

    public IReadOnlyList<ShotModel> SelectedShots =>
        SelectedPages
            .SelectMany(page => page.Columns)
            .SelectMany(column => column.Rows)
            .Where(row => row.IsSelected)
            .Select(row => row.Shot)
            .ToList();

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAnyDaySelected));
        OnPropertyChanged(nameof(IsAnyShotSelected));
    }

    private void OnDayPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ShotDayRowViewModel { IsSelected: true } selectedDay)
        {
            foreach (ShotDayRowViewModel day in Days.Where(day => day != selectedDay && day.IsSelected))
            {
                day.IsSelected = false;
            }
        }

        NotifySelectionChanged();
    }
}
