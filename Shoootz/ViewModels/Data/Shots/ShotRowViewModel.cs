using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Shot;

namespace Shoootz.ViewModels.Data.Shots;

internal partial class ShotRowViewModel(ShotModel shot) : ObservableObject
{
    public string? CompetitionName => Shot.Competition?.DisplayName;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public bool IsSourceManual => Shot.Source == ShotSourceType.Manual;

    public bool IsSourceReceiver => Shot.Source == ShotSourceType.Receiver;

    public string ShooterName => $"{Shot.Shooter?.Lastname} {Shot.Shooter?.Firstname}";

    public ShotModel Shot { get; } = shot;
}
