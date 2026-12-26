using System;
using System.Collections.Generic;
using System.Linq;
using Networking.Dtos;
using Units;

namespace BattleSystem
{
    public class BattleMatchData
    {
        public int OpponentUserId { get; }
        public string OpponentNickname { get; }
        public IReadOnlyList<BattleDeckUnitResponse> PlayerUnits { get; }
        public IReadOnlyList<BattleDeckUnitResponse> OpponentUnits { get; }

        public BattleMatchData(IEnumerable<BattleDeckUnitResponse> playerUnits, MatchmakingResponse match)
        {
            if (match == null || match.OpponentUserId <= 0) throw new ArgumentException("상대 정보를 불러오지 못했습니다.");
            OpponentUserId = match.OpponentUserId;
            OpponentNickname = match.OpponentNickname;
            PlayerUnits = CopyDeck(playerUnits);
            OpponentUnits = CopyDeck(match.OpponentDeck?.Units);
        }

        private static IReadOnlyList<BattleDeckUnitResponse> CopyDeck(IEnumerable<BattleDeckUnitResponse> source)
        {
            var units = source?.ToArray();
            if (units == null || units.Length == 0 || units.Length > UnitDeck.Capacity
                || units.Any(unit => unit == null || unit.UnitDefinitionId <= 0)
                || units.Select(unit => unit.UnitDefinitionId).Distinct().Count() != units.Length)
                throw new ArgumentException("덱 정보를 확인해주세요. 유닛을 1~3개까지 중복 없이 편성해야 합니다.");
            return Array.AsReadOnly(units.Select(unit => new BattleDeckUnitResponse
            {
                UserUnitId = unit.UserUnitId, UnitDefinitionId = unit.UnitDefinitionId,
                Name = unit.Name, Level = unit.Level
            }).ToArray());
        }
    }
}
