namespace HumanBattleServer.Entities;

public class GuildJoinRequest
{
    public int Id { get; set; }
    public int GuildId { get; set; }
    public Guild Guild { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public GuildJoinRequestStatus Status { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
}
