using System.ComponentModel.DataAnnotations;

namespace HumanBattleServer.Dtos;

public class SaveDeckRequest
{
    [Required, MaxLength(3)]
    public List<int> UnitDefinitionIds { get; set; } = new();
}
