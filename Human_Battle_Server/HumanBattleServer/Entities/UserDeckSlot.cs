namespace HumanBattleServer.Entities;

public class UserDeckSlot
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int Position { get; set; }
    public int UnitDefinitionId { get; set; }
    public UnitDefinition UnitDefinition { get; set; } = null!;
}
