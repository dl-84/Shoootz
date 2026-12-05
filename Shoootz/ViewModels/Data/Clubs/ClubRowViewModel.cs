using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Club;

namespace Shoootz.ViewModels.Data.Clubs;

internal partial class ClubRowViewModel(ClubModel club) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public ClubModel Club { get; } = club;
}
