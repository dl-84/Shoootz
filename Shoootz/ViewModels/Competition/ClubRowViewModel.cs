using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Club;

namespace Shoootz.ViewModels.Competition;

internal partial class ClubRowViewModel(ClubModel club) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public ClubModel Club { get; } = club;
}
