using System.ComponentModel.DataAnnotations;

namespace HumanBattleServer.Entities;

public class Guild
{
    public int Id { get; set; }
    [Required, MaxLength(50)]
    public string Name { get; set; } = null!;
    [Required, MaxLength(100)]
    public string NormalizedName { get; set; } = null!;
    public GuildJoinMode JoinMode { get; set; } = GuildJoinMode.Approval;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid Revision { get; set; } = Guid.NewGuid();
    public ICollection<GuildMember> Members { get; set; } = new List<GuildMember>();
}
