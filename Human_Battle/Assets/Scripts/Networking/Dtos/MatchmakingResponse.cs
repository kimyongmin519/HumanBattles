using System;

namespace Networking.Dtos
{
    public class MatchmakingResponse
    {
        public int OpponentUserId { get; set; }
        public string OpponentNickname { get; set; }
        public BattleDeckResponse OpponentDeck { get; set; }
        public DateTime MatchedAt { get; set; }
    }
}
