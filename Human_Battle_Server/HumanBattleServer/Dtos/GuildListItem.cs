namespace HumanBattleServer.Dtos;

public class GuildListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string JoinMode { get; set; } = null!;
    public int MemberCount { get; set; }
    public int Capacity { get; set; }
}
