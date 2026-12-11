using System.Collections.Generic;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

internal class ShotDayGroupViewModel(IReadOnlyList<ShotDisciplineRowViewModel> disciplines)
{
    public IReadOnlyList<ShotDisciplineRowViewModel> Disciplines { get; } = disciplines;
}
