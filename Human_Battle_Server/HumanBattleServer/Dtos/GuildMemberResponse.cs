namespace HumanBattleServer.Dtos;

public class GuildMemberResponse
{
    public int UserId { get; set; }
    public string Nickname { get; set; } = null!;
    public string Role { get; set; } = null!;
    public DateTime JoinedAt { get; set; }
}
