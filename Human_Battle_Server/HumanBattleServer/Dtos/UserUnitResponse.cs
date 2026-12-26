using HumanBattleServer.Entities;

namespace HumanBattleServer.Dtos;

public class UserUnitResponse
{
    public int Id { get; set; }
    public int UnitDefinitionId { get; set; }
    public string Name { get; set; } = null!;
    public int Level { get; set; }
    public int CardCount { get; set; }
    
    public static UserUnitResponse FromEntity(UserUnit unit, string name) => new()
    {
        Id = unit.Id,
        UnitDefinitionId = unit.UnitDefinitionId,
        Name = name,
        Level = unit.Level,
        CardCount = unit.CardCount
    };
}
