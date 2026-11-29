using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using Result;
using Shoootz.Extensions;
using Shoootz.Models.Error;
using Shoootz.Models.Shooter;
using Shoootz.Services.Store;

namespace Shoootz.ViewModels.Competition;

internal partial class ShooterResultViewModel : Services.ListFilterService<ShooterRowViewModel>
{
    private readonly IStoreService _storeService;

    public ShooterResultViewModel(IStoreService storeService)
    {
        _storeService = storeService;

        _ = LoadShootersAsync();
    }

    public event Action<string>? ErrorOccurred;

    [ObservableProperty]
    public partial ShooterRowViewModel? SelectedRow { get; set; }

    public AvaloniaList<ShooterRowViewModel> Shooters => Items;

    protected override bool Matches(ShooterRowViewModel item, string searchText)
    {
        ShooterModel shooter = item.Shooter;

        return (shooter.Lastname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (shooter.Firstname?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (shooter.Club?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || shooter
                .Birthyear.ToString(CultureInfo.InvariantCulture)
                .Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || EnumConverter.ToDisplayText(shooter.Gender).Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    private async Task LoadShootersAsync()
    {
        Result<List<ShooterModel>, StoreReadErrorModel> result = await _storeService.GetShootersAsync();

        result.Match(
            shooters =>
                SetItems(
                    shooters.Where(shooter => shooter.ShotCount > 0).Select(shooter => new ShooterRowViewModel(shooter))
                ),
            error => ErrorOccurred?.Invoke(error.Value.Message)
        );
    }
}
