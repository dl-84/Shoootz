using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Shot;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

internal class ShotSelectionDialogViewModel : ObservableObject
{
    public ShotSelectionDialogViewModel(IEnumerable<ShotModel> shots)
    {
        Days = shots
            .GroupBy(shot => shot.ShotDateTime.Date)
            .OrderByDescending(day => day.Key)
            .Select(day => new ShotDayGroupViewModel(BuildDisciplines(day.Key, day)))
            .ToList();

        Disciplines = Days.SelectMany(day => day.Disciplines).ToList();

        if (Disciplines.Count > 0)
        {
            Disciplines[0].IsSelected = true;
        }

        foreach (ShotDisciplineRowViewModel discipline in Disciplines)
        {
            discipline.PropertyChanged += OnDisciplinePropertyChanged;
        }
    }

    public IReadOnlyList<ShotDayGroupViewModel> Days { get; }

    public IReadOnlyList<ShotDisciplineRowViewModel> Disciplines { get; }

    public bool IsAnyDisciplineSelected => Disciplines.Any(discipline => discipline.IsSelected);

    public IReadOnlyList<ShotModel> SelectedShots =>
        Disciplines.Where(discipline => discipline.IsSelected).SelectMany(discipline => discipline.Shots).ToList();

    private static List<ShotDisciplineRowViewModel> BuildDisciplines(DateTime date, IEnumerable<ShotModel> dayShots)
    {
        return dayShots
            .GroupBy(shot => (shot.DiscType, DisciplineName: shot.Competition?.Competition))
            .OrderBy(group => group.Key.DiscType, StringComparer.Ordinal)
            .ThenBy(group => group.Key.DisciplineName, StringComparer.Ordinal)
            .Select(
                (group, index) =>
                    new ShotDisciplineRowViewModel(date, group.Key.DiscType, group.Key.DisciplineName, group.ToList())
                    {
                        IsFirstOfDay = index == 0,
                    }
            )
            .ToList();
    }

    private void DeselectOtherGroups(ShotDisciplineRowViewModel selected)
    {
        foreach (
            ShotDisciplineRowViewModel discipline in Disciplines.Where(discipline =>
                discipline.IsSelected && (discipline.Date != selected.Date || discipline.DiscType != selected.DiscType)
            )
        )
        {
            discipline.IsSelected = false;
        }
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(IsAnyDisciplineSelected));
    }

    private void OnDisciplinePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            sender is ShotDisciplineRowViewModel { IsSelected: true } selected
            && e.PropertyName == nameof(ShotDisciplineRowViewModel.IsSelected)
        )
        {
            DeselectOtherGroups(selected);
        }

        NotifySelectionChanged();
    }
}
