namespace Shoootz.Models.Club;

internal class ClubModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Number { get; set; }

    public int ShooterCount { get; set; }

    public int ShotCount { get; set; }
}
