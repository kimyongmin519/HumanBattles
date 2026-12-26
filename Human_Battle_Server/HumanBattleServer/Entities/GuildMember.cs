namespace HumanBattleServer.Entities;

public class GuildMember
{
    public int Id { get; set; }
    public int GuildId { get; set; }
    public Guild Guild { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public GuildRole Role { get; set; } = GuildRole.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
