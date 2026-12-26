namespace HumanBattleServer.Entities;

public class UserUnit
{
    public int Id { get; set; }
    
    public int UserId { get; set; }
    public User? User { get; set; } = null!;
    
    public int UnitDefinitionId { get; set; }
    public UnitDefinition UnitDefinition { get; set; } = null!;

    public int Level { get; set; } = 1;
    public int CardCount { get; set; }
}
