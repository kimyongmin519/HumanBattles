using HumanBattleServer.Dtos;
using HumanBattleServer.Entities;
using Microsoft.EntityFrameworkCore;

namespace HumanBattleServer.Service;

public class UserDeckService
{
    private readonly AppDbContext _db;

    public UserDeckService(AppDbContext db) => _db = db;

    public async Task<DeckResponse?> GetAsync(int userId, CancellationToken ct = default)
    {
        if (!await _db.Users.AnyAsync(user => user.Id == userId, ct)) return null;
        return new DeckResponse
        {
            UnitDefinitionIds = await _db.UserDeckSlots.AsNoTracking()
                .Where(slot => slot.UserId == userId).OrderBy(slot => slot.Position)
                .Select(slot => slot.UnitDefinitionId).ToListAsync(ct)
        };
    }

    public async Task<DeckResponse?> SaveAsync(int userId, IReadOnlyList<int> unitIds, CancellationToken ct = default)
    {
        if (unitIds.Count > 3) throw new ArgumentException("덱에는 최대 3개의 유닛을 편성할 수 있습니다.");
        if (unitIds.Any(id => id <= 0) || unitIds.Distinct().Count() != unitIds.Count)
            throw new ArgumentException("올바른 유닛을 중복 없이 선택해주세요.");
        int ownedCount = await _db.UserUnits.CountAsync(unit =>
            unit.UserId == userId && unitIds.Contains(unit.UnitDefinitionId), ct);
        if (ownedCount != unitIds.Count) throw new ArgumentException("획득한 유닛만 덱에 편성할 수 있습니다.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        User? user = await _db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct);
        if (user is null) return null;
        user.DeckRevision = Guid.NewGuid();
        await _db.SaveChangesAsync(ct);
        await _db.UserDeckSlots.Where(slot => slot.UserId == userId).ExecuteDeleteAsync(ct);
        _db.UserDeckSlots.AddRange(unitIds.Select((id, position) => new UserDeckSlot
        {
            UserId = userId, Position = position, UnitDefinitionId = id
        }));
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new DeckResponse { UnitDefinitionIds = unitIds.ToList() };
    }
}
