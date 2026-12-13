namespace Shoootz.DisagOriginUpdMessage;

public class DisagShotDto
{
    public DisagShooterDto? Shooter { get; set; }

    public DisagCompetitionDto? Competition { get; set; }

    public DisagDiscType DiscType { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public decimal Distance { get; set; }

    public int Count { get; set; }

    public decimal DecValue { get; set; }

    public bool IsValid { get; set; }

    public bool IsWarmup { get; set; }

    public bool IsHot { get; set; }

    public DisagMenuItemDto? MenuItem { get; set; }
}
