using System.Data;
using HumanBattleServer.Dtos;
using HumanBattleServer.Entities;
using Microsoft.EntityFrameworkCore;

namespace HumanBattleServer.Service;

public class MatchmakingService
{
    private readonly AppDbContext _db;

    public MatchmakingService(AppDbContext db) => _db = db;

    public async Task<MatchmakingResponse> MatchAsync(int userId, CancellationToken ct = default)
    {
        // 후보 수 조회부터 덱 읽기까지 동일한 스냅샷을 사용한다.
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        await RequireUserAsync(userId, ct);
        var candidates = _db.Users.AsNoTracking()
            .Where(user => user.Id != userId && _db.UserDeckSlots.Any(slot => slot.UserId == user.Id));
        int count = await candidates.CountAsync(ct);
        if (count == 0)
            throw new MatchmakingOperationException(404, "NoOpponent", "매칭 가능한 상대가 없습니다.");

        var opponent = await candidates.OrderBy(user => user.Id).Skip(Random.Shared.Next(count))
            .Select(user => new { user.Id, user.Nickname }).FirstAsync(ct);
        var units = await (from slot in _db.UserDeckSlots.AsNoTracking()
            join unit in _db.UserUnits.AsNoTracking()
                on new { slot.UserId, slot.UnitDefinitionId } equals new { unit.UserId, unit.UnitDefinitionId }
            where slot.UserId == opponent.Id
            orderby slot.Position
            select new BattleDeckUnitResponse
            {
                UserUnitId = unit.Id, UnitDefinitionId = unit.UnitDefinitionId,
                Name = unit.UnitDefinition.Name, Level = unit.Level
            }).ToListAsync(ct);
        await transaction.CommitAsync(ct);
        return new MatchmakingResponse
        {
            OpponentUserId = opponent.Id, OpponentNickname = opponent.Nickname,
            OpponentDeck = new BattleDeckResponse { Units = units }, MatchedAt = DateTime.UtcNow
        };
    }

    private async Task<User> RequireUserAsync(int userId, CancellationToken ct)
        => await _db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct)
            ?? throw new MatchmakingOperationException(404, "UserNotFound", "사용자를 찾을 수 없습니다.");

}
