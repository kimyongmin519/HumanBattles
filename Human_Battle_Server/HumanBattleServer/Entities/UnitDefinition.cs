using System.ComponentModel.DataAnnotations;

namespace HumanBattleServer.Entities;

public class UnitDefinition
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = null!;
}