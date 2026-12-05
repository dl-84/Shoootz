using System.Collections.Generic;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDetailDialog;

internal class ShotPageViewModel(IReadOnlyList<ShotColumnViewModel> columns, string? heading, bool isLastOfDay)
{
    public IReadOnlyList<ShotColumnViewModel> Columns { get; } = columns;

    public string? Heading { get; } = heading;

    public bool IsContinuation => Heading is null;

    public bool IsLastOfDay { get; } = isLastOfDay;
}
