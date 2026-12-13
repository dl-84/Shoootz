namespace Shoootz.Models.Shot;

internal class CompetitionModel
{
    public required string Competition { get; init; }

    public string? Discipline { get; init; }

    public string DisplayName => string.IsNullOrWhiteSpace(Discipline) ? Competition : $"{Competition} – {Discipline}";
}
