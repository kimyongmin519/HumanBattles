using HumanBattleServer.Entities;
using HumanBattleServer.Service;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HumanBattleServer.Tests;

// 기존의 임시 MySQL DB 및 HTTP 서버 픽스처를 함께 사용한다.
public partial class GuildIntegrationTests
{
    [TestMethod]
    public async Task MatchmakingUsesSharedDeckOrderCurrentLevelsAndEligibleOpponents()
    {
        Player[] players = await PlayersAsync(3);
        await using var db = new AppDbContext(_dbOptions);
        // 다른 테스트가 남긴 덱을 비워 후보 없는 상태부터 검증한다 (임시 테스트 DB).
        await db.UserDeckSlots.ExecuteDeleteAsync();
        var first = new UserUnit { UserId = players[0].Id, UnitDefinitionId = 1, Level = 2 };
        var second = new UserUnit { UserId = players[0].Id, UnitDefinitionId = 2, Level = 4 };
        var other = new UserUnit { UserId = players[1].Id, UnitDefinitionId = 1, Level = 3 };
        db.UserUnits.AddRange(first, second, other);
        await db.SaveChangesAsync();
        try
        {
            await CallAsync(HttpMethod.Post, "api/matchmaking", null, 401);
            var noOpponent = await CallAsync(HttpMethod.Post, "api/matchmaking", players[0], 404);
            Assert.AreEqual("NoOpponent", noOpponent.GetProperty("code").GetString());
            var missing = new User { Id = int.MaxValue, Username = "missing", Nickname = "missing" };
            var missingPlayer = new Player(missing.Id, new TokenService(_tokenConfig).CreateToken(missing).token);
            var notFound = await CallAsync(HttpMethod.Post, "api/matchmaking", missingPlayer, 404);
            Assert.AreEqual("UserNotFound", notFound.GetProperty("code").GetString());

            await CallAsync(HttpMethod.Put, "api/units/deck", players[0], 200,
                new { unitDefinitionIds = new[] { 2, 1 } });
            await CallAsync(HttpMethod.Post, "api/matchmaking", players[0], 404);
            var match = await CallAsync(HttpMethod.Post, "api/matchmaking", players[1], 200);
            Assert.AreEqual(players[0].Id, match.GetProperty("opponentUserId").GetInt32());
            var units = match.GetProperty("opponentDeck").GetProperty("units");
            CollectionAssert.AreEqual(new[] { second.Id, first.Id }, units.EnumerateArray()
                .Select(unit => unit.GetProperty("userUnitId").GetInt32()).ToArray());
            CollectionAssert.AreEqual(new[] { 2, 1 }, units.EnumerateArray()
                .Select(unit => unit.GetProperty("unitDefinitionId").GetInt32()).ToArray());
            Assert.AreEqual(4, units[0].GetProperty("level").GetInt32());
            Assert.AreEqual("카우보이", units[0].GetProperty("name").GetString());

            await CallAsync(HttpMethod.Put, "api/units/deck", players[1], 200,
                new { unitDefinitionIds = new[] { 1 } });
            other.Level = 7;
            await db.SaveChangesAsync();
            match = await CallAsync(HttpMethod.Post, "api/matchmaking", players[0], 200);
            Assert.AreEqual(players[1].Id, match.GetProperty("opponentUserId").GetInt32());
            Assert.AreEqual("테스트유저", match.GetProperty("opponentNickname").GetString());
            var unit = match.GetProperty("opponentDeck").GetProperty("units")[0];
            Assert.AreEqual(other.Id, unit.GetProperty("userUnitId").GetInt32());
            Assert.AreEqual(7, unit.GetProperty("level").GetInt32());
            Assert.AreEqual(DateTimeKind.Utc, match.GetProperty("matchedAt").GetDateTime().Kind);
            Assert.IsFalse(match.TryGetProperty("passwordHash", out _));

            // 자신의 덱이 없어도 요청할 수 있고, 빈 덱 유저는 후보에서 제외된다.
            for (int attempt = 0; attempt < 10; attempt++)
            {
                match = await CallAsync(HttpMethod.Post, "api/matchmaking", players[2], 200);
                Assert.IsTrue(new[] { players[0].Id, players[1].Id }.Contains(match.GetProperty("opponentUserId").GetInt32()));
            }
            await CallAsync(HttpMethod.Put, "api/units/deck", players[1], 200,
                new { unitDefinitionIds = Array.Empty<int>() });
            await CallAsync(HttpMethod.Post, "api/matchmaking", players[0], 404);
        }
        finally
        {
            int[] ids = players.Select(player => player.Id).ToArray();
            await db.UserDeckSlots.Where(slot => ids.Contains(slot.UserId)).ExecuteDeleteAsync();
        }
    }
}
