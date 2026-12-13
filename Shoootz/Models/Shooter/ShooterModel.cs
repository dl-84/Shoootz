using System;

namespace Shoootz.Models.Shooter;

internal class ShooterModel
{
    private const int MaximumAge = 100;

    public int Birthyear { get; set; }

    public string? Club { get; set; }

    public string? Firstname { get; set; }

    public GenderType? Gender { get; set; }

    public string? Id { get; set; }

    public string? Lastname { get; set; }

    public int ShotCount { get; set; }

    public int Startnumber { get; set; }

    public string? Team { get; set; }

    public static bool IsValidBirthyear(int birthyear)
    {
        int currentYear = DateTime.Now.Year;

        return birthyear >= currentYear - MaximumAge && birthyear <= currentYear;
    }
}
