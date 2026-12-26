namespace HumanBattleServer.Dtos;

public class MatchmakingResponse
{
    public int OpponentUserId { get; set; }
    public string OpponentNickname { get; set; } = null!;
    public BattleDeckResponse OpponentDeck { get; set; } = null!;
    public DateTime MatchedAt { get; set; }
}
