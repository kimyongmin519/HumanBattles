using System.ComponentModel.DataAnnotations;

namespace HumanBattleServer.Dtos;

public class GrantUnitCardsRequest
{
    [Range(1, int.MaxValue)]
    public int UnitDefinitionId { get; set; }

    [Range(1, 1000)]
    public int Amount { get; set; }
}