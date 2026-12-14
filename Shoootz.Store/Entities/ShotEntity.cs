using System.ComponentModel.DataAnnotations;
using Shoootz.Store.Types;

namespace Shoootz.Store.Entities;

public class ShotEntity
{
    public CompetitionEntity? Competition { get; set; }

    public int? CompetitionId { get; set; }

    public int Count { get; set; }

    public double DecValue { get; set; }

    public double? Distance { get; set; }

    public int Id { get; set; }

    public bool IsEdited { get; set; }

    public bool IsHot { get; set; }

    public bool IsValid { get; set; }

    public DateTime ShotDateTime { get; set; }

    [MaxLength(10)]
    public string? ShooterId { get; set; }

    public ShooterEntity? Shooter { get; set; }

    public ShotSourceType Source { get; set; }

    [MaxLength(10)]
    public string? WeaponType { get; set; }

    public int X { get; set; }

    public int Y { get; set; }
}
