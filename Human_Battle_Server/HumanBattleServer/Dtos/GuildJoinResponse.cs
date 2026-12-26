namespace HumanBattleServer.Dtos;

public class GuildJoinResponse
{
    public string Status { get; set; } = null!;
    public GuildResponse? Guild { get; set; }
    public int? RequestId { get; set; }
}
