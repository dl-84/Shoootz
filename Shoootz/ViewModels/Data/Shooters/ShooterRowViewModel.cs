using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Shoootz.Extensions;
using Shoootz.Models.Shooter;

namespace Shoootz.ViewModels.Data.Shooters;

internal partial class ShooterRowViewModel(ShooterModel shooter) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public ShooterModel Shooter { get; } = shooter;

    public bool Matches(string searchText) =>
        (Shooter.Lastname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || (Shooter.Firstname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || (Shooter.Club?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
        || Shooter
            .Birthyear.ToString(CultureInfo.InvariantCulture)
            .Contains(searchText, StringComparison.OrdinalIgnoreCase)
        || EnumConverter.ToDisplayText(Shooter.Gender).Contains(searchText, StringComparison.OrdinalIgnoreCase);
}
