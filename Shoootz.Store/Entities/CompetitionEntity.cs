using System.ComponentModel.DataAnnotations;

namespace Shoootz.Store.Entities;

public class CompetitionEntity
{
    [MaxLength(100)]
    public string Competition { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Discipline { get; set; }

    public int Id { get; set; }

    public ICollection<ShotEntity> Shots { get; set; } = [];
}
