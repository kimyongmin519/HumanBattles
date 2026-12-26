namespace HumanBattleServer.Dtos;

public class GuildJoinRequestItem
{
    public int Id { get; set; }
    public int GuildId { get; set; }
    public string GuildName { get; set; } = null!;
    public int UserId { get; set; }
    public string Nickname { get; set; } = null!;
    public DateTime RequestedAt { get; set; }
}
