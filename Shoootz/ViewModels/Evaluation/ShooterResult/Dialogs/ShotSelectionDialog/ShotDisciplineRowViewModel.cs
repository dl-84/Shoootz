using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Extensions;
using Shoootz.Models.Shot;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

internal partial class ShotDisciplineRowViewModel(
    DateTime date,
    string? discType,
    string? disciplineName,
    IReadOnlyList<ShotModel> shots
) : ObservableObject
{
    public DateTime Date => date;

    public string DateText => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public string? DiscType => discType;

    public string DiscTypeText => EnumConverter.ToDiscTypeDisplayText(discType);

    public string DisciplineText =>
        disciplineName
        ?? LocalizationService.Instance[
            Shots.All(shot => shot.Source == ShotSourceType.Manual)
                ? nameof(Messages.ShotSourceManualTooltip)
                : nameof(Messages.NoDiscipline)
        ];

    public bool IsFirstOfDay { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public int ShotCount => Shots.Count;

    public IReadOnlyList<ShotModel> Shots { get; } = shots;
}
