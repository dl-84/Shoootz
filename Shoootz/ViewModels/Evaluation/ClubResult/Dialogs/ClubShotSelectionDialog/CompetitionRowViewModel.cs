using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Shot;
using Shoootz.Services.ResultSheets.Common;

namespace Shoootz.ViewModels.Evaluation.ClubResult.Dialogs.ClubShotSelectionDialog;

internal partial class CompetitionRowViewModel(DateTime date, string? competition, IReadOnlyList<ShotModel> shots)
    : ObservableObject
{
    public string CompetitionText => competition ?? LocalizationService.Instance[nameof(Messages.NoCompetition)];

    public string DateText => Formater.Date(date);

    public bool IsFirstOfDay { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public IReadOnlyList<ShotModel> Shots { get; } = shots;
}
