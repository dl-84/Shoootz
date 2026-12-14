using System;
using System.Collections.Generic;
using System.Linq;
using Shoootz.Models.ResultSheets.Club;
using Shoootz.Models.ResultSheets.Shooter;
using Shoootz.Models.Shooter;
using ShooterShotDataMapper = Shoootz.Services.ResultSheets.Shooter.ShotDataMapper;

namespace Shoootz.Services.ResultSheets.Club;

internal static class ShotDataMapper
{
    public static List<ClubSheetModel> Map(string clubName, IEnumerable<Models.Shot.ShotModel> shots)
    {
        return
        [
            .. shots
                .Where(shot => shot.IsValid && shot.Shooter is not null)
                .OrderBy(shot => shot.ShotDateTime)
                .GroupBy(shot => (shot.ShotDateTime.Date, shot.Competition?.Competition))
                .Select(group => BuildSheet(clubName, group.Key.Date, group.Key.Competition, [.. group])),
        ];
    }

    private static WeaponTypeGroupModel BuildGroup(string weaponType, IEnumerable<Models.Shot.ShotModel> shots)
    {
        return new WeaponTypeGroupModel
        {
            Shooters =
            [
                .. shots
                    .GroupBy(shot => shot.Shooter!.Id)
                    .Select(group => BuildShooter([.. group]))
                    .OrderByDescending(shooter => shooter.Shots.Sum(shot => shot.Rings))
                    .ThenByDescending(shooter => shooter.Shots.Sum(shot => shot.Tenths))
                    .ThenBy(shooter => shooter.BestDistance ?? decimal.MaxValue)
                    .ThenBy(shooter => shooter.Name, StringComparer.CurrentCulture),
            ],
            WeaponType = weaponType,
        };
    }

    private static ClubSheetModel BuildSheet(
        string clubName,
        DateTime date,
        string? competition,
        List<Models.Shot.ShotModel> shots
    )
    {
        return new ClubSheetModel
        {
            ClubName = clubName,
            Competition = competition,
            Date = date,
            Groups =
            [
                .. shots
                    .GroupBy(shot => shot.WeaponType ?? string.Empty)
                    .OrderBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group => BuildGroup(group.Key, group)),
            ],
            ShooterCount = shots.Select(shot => shot.Shooter!.Id).Distinct().Count(),
        };
    }

    private static RankedShooterModel BuildShooter(List<Models.Shot.ShotModel> shots)
    {
        ShooterModel shooter = shots[0].Shooter!;

        return new RankedShooterModel
        {
            Name = string.Join(
                " ",
                new[] { shooter.Firstname, shooter.Lastname }.Where(name => !string.IsNullOrWhiteSpace(name))
            ),
            Series =
            [
                .. shots
                    .Select((shot, index) => ShooterShotDataMapper.BuildShot(shot, index + 1, null))
                    .Chunk(SeriesModel.Capacity)
                    .Select((seriesShots, index) => new SeriesModel { Number = index + 1, Shots = seriesShots }),
            ],
        };
    }
}
