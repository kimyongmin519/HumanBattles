namespace HumanBattleServer.Dtos;

public class GuildResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string JoinMode { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public int MemberCount { get; set; }
    public int Capacity { get; set; }
    public List<GuildMemberResponse> Members { get; set; } = new();
}
