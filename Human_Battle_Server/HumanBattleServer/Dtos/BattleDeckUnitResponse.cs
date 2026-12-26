namespace HumanBattleServer.Dtos;

public class BattleDeckUnitResponse
{
    public int UserUnitId { get; set; }
    public int UnitDefinitionId { get; set; }
    public string Name { get; set; } = null!;
    public int Level { get; set; }
}
