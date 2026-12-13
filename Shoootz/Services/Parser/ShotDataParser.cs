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

            if (message.Objects?.Count is not 1)
            {
                return new Error<ShotCategoryType>(ShotCategoryType.IncorrectNumberOfObjects);
            }

            if (message.Objects[0] is not DisagShotDto disagShot)
            {
                return new Error<ShotCategoryType>(ShotCategoryType.IsNotTypeOfShot);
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
            Gender = GenderType.Male, // Hardcoded because the UDP data don't contain this data field.
            Lastname = disagShooter.Lastname,
            Startnumber = disagShooter.Startnumber,
            Team = disagShooter.Team?.Name,
        };
    }

    private static CompetitionModel? MapToCompetition(DisagShotDto disagShot)
    {
        string? menuPointName = RemoveDiscType(disagShot.MenuItem?.MenuPointName, disagShot.DiscType.ToString());

        if (!string.IsNullOrWhiteSpace(disagShot.Competition?.Name))
        {
            return new CompetitionModel { Competition = disagShot.Competition.Name, Discipline = menuPointName };
        }

        return string.IsNullOrWhiteSpace(menuPointName) ? null : new CompetitionModel { Competition = menuPointName };
    }

    private static string? RemoveDiscType(string? menuPointName, string discType)
    {
        if (menuPointName is null)
        {
            return null;
        }

        List<string> words = menuPointName.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        while (words.Count > 1 && string.Equals(words[0], discType, StringComparison.OrdinalIgnoreCase))
        {
            words.RemoveAt(0);
        }

        while (words.Count > 1 && string.Equals(words[^1], discType, StringComparison.OrdinalIgnoreCase))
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
            DiscType = disagShot.DiscType.ToString(),
            Distance = (double)disagShot.Distance,
            IsHot = disagShot.IsHot,
            IsValid = disagShot.IsValid,
            ShotDateTime = DateTime.Now,
            Shooter = MapToShooter(disagShot.Shooter),
            X = disagShot.X,
            Y = disagShot.Y,
        };
    }
}
