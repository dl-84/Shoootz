using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Shot;
using Shoootz.ViewModels.Competition;
using Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDetailDialog;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDialog;

internal partial class ShotDayRowViewModel(DateTime date, IReadOnlyList<ShotModel> shots) : ObservableObject
{
    private const int ColumnsPerPage = 4;

    private const int RowsPerColumn = 10;

    private IReadOnlyList<ShotPageViewModel>? _pages;

    public string DateText => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public string DiscTypes
    {
        get
        {
            string discTypes = string.Join(
                "/",
                Shots.Select(shot => shot.DiscType).Where(discType => !string.IsNullOrEmpty(discType)).Distinct()
            );

            return string.IsNullOrEmpty(discTypes) ? "–" : discTypes;
        }
    }

    public bool IsAnyShotSelected => Pages.Any(page => page.Columns.Any(column => column.IsAllSelected != false));

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public IReadOnlyList<ShotPageViewModel> Pages => _pages ??= BuildPages();

    public int ShotCount => Shots.Count;

    public IReadOnlyList<ShotModel> Shots { get; } = shots;

    private List<ShotColumnViewModel> BuildColumns(ShotRowViewModel[] pageRows)
    {
        List<ShotRowViewModel[]> columns = pageRows.Chunk(RowsPerColumn).ToList();
        List<ShotColumnViewModel> columnViewModels = columns
            .Select((rows, columnIndex) => new ShotColumnViewModel(rows, columnIndex == columns.Count - 1))
            .ToList();

        foreach (ShotColumnViewModel column in columnViewModels)
        {
            column.PropertyChanged += (_, _) => OnPropertyChanged(nameof(IsAnyShotSelected));
        }

        return columnViewModels;
    }

    private List<ShotPageViewModel> BuildPages()
    {
        string heading = string.Join(
            " · ",
            DateText,
            $"{ShotCount} {LocalizationService.Instance[nameof(Messages.Shot)]}",
            DiscTypes
        );
        List<ShotRowViewModel[]> pages = Shots
            .Select(shot => new ShotRowViewModel(shot) { IsSelected = true })
            .Chunk(RowsPerColumn * ColumnsPerPage)
            .ToList();

        return pages
            .Select(
                (pageRows, pageIndex) =>
                    new ShotPageViewModel(
                        BuildColumns(pageRows),
                        pageIndex == 0 ? heading : null,
                        pageIndex == pages.Count - 1
                    )
            )
            .ToList();
    }
}
