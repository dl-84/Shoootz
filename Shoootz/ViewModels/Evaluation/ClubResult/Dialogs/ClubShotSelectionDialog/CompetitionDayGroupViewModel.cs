using System.Collections.Generic;

namespace Shoootz.ViewModels.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;

internal class CompetitionDayGroupViewModel(IReadOnlyList<CompetitionRowViewModel> competitions)
{
    public IReadOnlyList<CompetitionRowViewModel> Competitions { get; } = competitions;
}
