using HumanBattleServer.Dtos;
using HumanBattleServer.Entities;
using Microsoft.EntityFrameworkCore;

namespace HumanBattleServer.Service;

public class UserUnitService
{
    private readonly AppDbContext _db;

    public UserUnitService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<UserUnitResponse>> GetByUserIdAsync(int userId)
    {
        return await _db.UserUnits
            .AsNoTracking()
            .Where(unit => unit.UserId == userId)
            .OrderBy(unit => unit.Id)
            .Select(unit => new UserUnitResponse
            {
                Id = unit.Id,
                UnitDefinitionId = unit.UnitDefinitionId,
                Name = unit.UnitDefinition.Name,
                Level = unit.Level,
                CardCount = unit.CardCount
            })
            .ToListAsync();
    }
    
    public async Task<UserUnitResponse?> AddCardsAsync(int userId, int unitDefinitionId, int amount)
    {
        if (unitDefinitionId <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitDefinitionId));

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        bool userExists = await _db.Users
            .AnyAsync(user => user.Id == userId);

        if (!userExists)
            return null;

        UnitDefinition? definition = await _db.UnitDefinitions
            .AsNoTracking()
            .FirstOrDefaultAsync(unit => unit.Id == unitDefinitionId);

        if (definition is null)
        {
            throw new ArgumentException(
                "등록되지 않은 유닛 종류입니다.",
                nameof(unitDefinitionId));
        }

        UserUnit? unit = await _db.UserUnits
            .FirstOrDefaultAsync(unit =>
                unit.UserId == userId
                && unit.UnitDefinitionId == unitDefinitionId);

        if (unit is null)
        {
            unit = new UserUnit
            {
                UserId = userId,
                UnitDefinitionId = unitDefinitionId,
                Level = 1,
                CardCount = amount - 1
            };

            _db.UserUnits.Add(unit);
        }
        else
        {
            unit.CardCount = checked(unit.CardCount + amount);
        }

        await _db.SaveChangesAsync();

        return UserUnitResponse.FromEntity(unit, definition.Name);
    }
    
    public async Task<List<UnitDefinitionResponse>> GetDefinitionsAsync()
    {
        return await _db.UnitDefinitions
            .AsNoTracking() //EF Core가 엔티티의 변경사항을 추적하지않게 함, 객체에 값 자체는 바뀌지만 EF Core가 추적하지않기 때문에 데이터베이스에 자동 저장되지않는다. 조회만 할때는 쓰는게 메모리 절약됨
            .OrderBy(unit => unit.Id)
            .Select(unit => new UnitDefinitionResponse
            {
                Id = unit.Id,
                Name = unit.Name
            })
            .ToListAsync();
    }
}
