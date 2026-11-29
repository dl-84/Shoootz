using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Models.Shooter;

namespace Shoootz.ViewModels.Competition;

internal partial class ShooterRowViewModel(ShooterModel shooter) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public ShooterModel Shooter { get; } = shooter;
}
