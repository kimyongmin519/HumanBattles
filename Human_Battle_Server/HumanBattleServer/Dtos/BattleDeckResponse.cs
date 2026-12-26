namespace HumanBattleServer.Dtos;

public class BattleDeckResponse
{
    public List<BattleDeckUnitResponse> Units { get; set; } = new();
}
