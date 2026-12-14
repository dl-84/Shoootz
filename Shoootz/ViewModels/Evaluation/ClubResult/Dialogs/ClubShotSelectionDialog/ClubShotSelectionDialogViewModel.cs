using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Shot;

namespace Shoootz.ViewModels.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;

internal class ClubShotSelectionDialogViewModel : ObservableObject
{
    public ClubShotSelectionDialogViewModel(IEnumerable<ShotModel> shots)
    {
        Days = shots
            .GroupBy(shot => shot.ShotDateTime.Date)
            .OrderByDescending(day => day.Key)
            .Select(day => new CompetitionDayGroupViewModel(BuildCompetitions(day.Key, day)))
            .ToList();

        Competitions = Days.SelectMany(day => day.Competitions).ToList();

        if (Competitions.Count > 0)
        {
            Competitions[0].IsSelected = true;
        }

        foreach (CompetitionRowViewModel competition in Competitions)
        {
            competition.PropertyChanged += OnCompetitionPropertyChanged;
        }
    }

    public IReadOnlyList<CompetitionRowViewModel> Competitions { get; }

    public IReadOnlyList<CompetitionDayGroupViewModel> Days { get; }

    public bool IsAnyCompetitionSelected => Competitions.Any(competition => competition.IsSelected);

    public IReadOnlyList<ShotModel> SelectedShots =>
        Competitions.Where(competition => competition.IsSelected).SelectMany(competition => competition.Shots).ToList();

    private static List<CompetitionRowViewModel> BuildCompetitions(DateTime date, IEnumerable<ShotModel> dayShots)
    {
        return dayShots
            .GroupBy(shot => shot.Competition?.Competition)
            .OrderBy(group => group.Key, StringComparer.CurrentCulture)
            .Select(
                (group, index) =>
                    new CompetitionRowViewModel(date, group.Key, group.ToList()) { IsFirstOfDay = index == 0 }
            )
            .ToList();
    }

    private void OnCompetitionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsAnyCompetitionSelected));
    }
}
