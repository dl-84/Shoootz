using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.ViewModels.Competition;

namespace Shoootz.ViewModels.Evaluation.ShooterResult.Dialogs.ShotSelectionDetailDialog;

internal class ShotColumnViewModel : ObservableObject
{
    private bool _isSelectingAll;

    public ShotColumnViewModel(IReadOnlyList<ShotRowViewModel> rows, bool isLast)
    {
        IsLast = isLast;
        Rows = rows;

        foreach (ShotRowViewModel row in Rows)
        {
            row.PropertyChanged += OnRowPropertyChanged;
        }
    }

    public bool? IsAllSelected
    {
        get => GetAllSelectedState();
        set => SetAllSelected(value);
    }

    public bool IsLast { get; }

    public IReadOnlyList<ShotRowViewModel> Rows { get; }

    private bool? GetAllSelectedState()
    {
        if (Rows.All(row => row.IsSelected))
        {
            return true;
        }

        return Rows.Any(row => row.IsSelected) ? null : false;
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_isSelectingAll)
        {
            OnPropertyChanged(nameof(IsAllSelected));
        }
    }

    private void SetAllSelected(bool? value)
    {
        if (value is not { } isSelected)
        {
            return;
        }

        _isSelectingAll = true;

        foreach (ShotRowViewModel row in Rows)
        {
            row.IsSelected = isSelected;
        }

        _isSelectingAll = false;
        OnPropertyChanged(nameof(IsAllSelected));
    }
}
