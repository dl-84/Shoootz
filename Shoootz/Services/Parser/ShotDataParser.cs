using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Result;
using Result.Types;
using Shoootz.DisagOriginUpdMessage;
using Shoootz.Models.Error;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;

namespace Shoootz.Services.Parser;

internal class ShotDataParser : IShotDataParser
{
    private const string SupportedKeyword = "Auflage";

    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true };

    public Result<ShotModel, ShotCategoryType> Run(string rawData)
    {
        try
        {
            DisagUdpMessageDto? message = JsonSerializer.Deserialize<DisagUdpMessageDto>(rawData, _options);

            if (message is null)
            {
                return new Error<ShotCategoryType>(ShotCategoryType.MessageIsNull);
            }

            if (message.Objects is not [{ } disagShot])
            {
                return new Error<ShotCategoryType>(ShotCategoryType.InvalidRecord);
            }

            if (string.IsNullOrEmpty(disagShot.Shooter?.Firstname) || string.IsNullOrEmpty(disagShot.Shooter?.Lastname))
            {
                return new Error<ShotCategoryType>(ShotCategoryType.HasMissingShooterData);
            }

            if (disagShot.IsWarmup)
            {
                return new Error<ShotCategoryType>(ShotCategoryType.IsWarmup);
            }

            return MapToShotModel(disagShot);
        }
        catch (Exception)
        {
            return new Error<ShotCategoryType>(ShotCategoryType.Exception);
        }
    }

    private static bool ContainsKeyword(string text, string keyword)
    {
        return text.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private static string DetectWeaponType(DisagDiscType discType, DisagMenuItemDto? menuItem)
    {
        string menuText = $"{menuItem?.MenuPointName} {menuItem?.MenuItemName}";

        if (ContainsKeyword(menuText, nameof(DisagDiscType.LGA)))
        {
            return nameof(DisagDiscType.LGA);
        }

        if (ContainsKeyword(menuText, nameof(DisagDiscType.LPA)))
        {
            return nameof(DisagDiscType.LPA);
        }

        if (ContainsKeyword(menuText, SupportedKeyword))
        {
            if (discType == DisagDiscType.LG)
            {
                return nameof(DisagDiscType.LGA);
            }

            if (discType == DisagDiscType.LP)
            {
                return nameof(DisagDiscType.LPA);
            }
        }

        return discType.ToString();
    }

    private static ShooterModel? MapToShooter(DisagShooterDto? disagShooter)
    {
        if (disagShooter is null)
        {
            return null;
        }

        return new ShooterModel
        {
            Birthyear = ShooterModel.IsValidBirthyear(disagShooter.Birthyear) ? disagShooter.Birthyear : 0,
            Club = disagShooter.Club?.Name,
            Firstname = disagShooter.Firstname,
            Gender = Enum.TryParse(disagShooter.Gender, true, out GenderType gender) ? gender : null,
            Lastname = disagShooter.Lastname,
            Startnumber = disagShooter.Startnumber,
            Team = disagShooter.Team?.Name,
        };
    }

    private static CompetitionModel? MapToCompetition(DisagShotDto disagShot)
    {
        string? menuPointName = RemoveWeaponTypes(disagShot.MenuItem?.MenuPointName, disagShot.DiscType.ToString());

        if (!string.IsNullOrWhiteSpace(disagShot.Competition?.Name))
        {
            return new CompetitionModel { Competition = disagShot.Competition.Name, Discipline = menuPointName };
        }

        return string.IsNullOrWhiteSpace(menuPointName) ? null : new CompetitionModel { Competition = menuPointName };
    }

    private static string? RemoveWeaponTypes(string? menuPointName, string discType)
    {
        if (menuPointName is null)
        {
            return null;
        }

        HashSet<string> weaponTypes =
        [
            with(StringComparer.OrdinalIgnoreCase),
            discType,
            nameof(DisagDiscType.LG),
            nameof(DisagDiscType.LGA),
            nameof(DisagDiscType.LP),
            nameof(DisagDiscType.LPA),
        ];

        List<string> words = menuPointName.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        while (words.Count > 1 && weaponTypes.Contains(words[0]))
        {
            words.RemoveAt(0);
        }

        while (words.Count > 1 && weaponTypes.Contains(words[^1]))
        {
            words.RemoveAt(words.Count - 1);
        }

        return string.Join(' ', words);
    }

    private static ShotModel MapToShotModel(DisagShotDto disagShot)
    {
        return new ShotModel
        {
            Competition = MapToCompetition(disagShot),
            Count = disagShot.Count,
            DecValue = (double)disagShot.DecValue,
            Distance = (double)disagShot.Distance,
            IsHot = disagShot.IsHot,
            IsValid = disagShot.IsValid,
            ShotDateTime = DateTime.Now,
            Shooter = MapToShooter(disagShot.Shooter),
            WeaponType = DetectWeaponType(disagShot.DiscType, disagShot.MenuItem),
            X = disagShot.X,
            Y = disagShot.Y,
        };
    }
}
