using HIS.Api.Data;
using HIS.Api.Models;
using HIS.Contracts.LaboratoryTests;
using Microsoft.EntityFrameworkCore;

namespace HIS.Api.Services;

public class LaboratoryTestService
{
    private readonly HisDbContext _db;

    public LaboratoryTestService(HisDbContext db)
    {
        _db = db;
    }

    public Task<List<LaboratoryTestDto>> GetAllAsync()
    {
        return _db.LaboratoryTests
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.LoincCode)
            .Select(x => new LaboratoryTestDto
            {
                Id = x.Id,
                LoincCode = x.LoincCode,
                Name = x.Name
            })
            .ToListAsync();
    }

    public Task<LaboratoryTestDto?> GetByIdAsync(Guid id)
    {
        return _db.LaboratoryTests
            .AsNoTracking()
            .Where(x => x.Id == id && !x.IsDeleted)
            .Select(x => new LaboratoryTestDto
            {
                Id = x.Id,
                LoincCode = x.LoincCode,
                Name = x.Name
            })
            .SingleOrDefaultAsync();
    }

    public async Task<(
        LaboratoryTestOperationResult Result,
        LaboratoryTestDto? Test)> CreateAsync(
            CreateLaboratoryTestRequest request)
    {
        var code = request.LoincCode.Trim();
        var name = request.Name.Trim();

        if (await _db.LaboratoryTests.AnyAsync(x =>
            x.LoincCode == code || x.Name == name))
        {
            return (LaboratoryTestOperationResult.Conflict, null);
        }

        var test = new LaboratoryTest
        {
            Id = Guid.NewGuid(),
            LoincCode = code,
            Name = name
        };

        _db.LaboratoryTests.Add(test);
        await _db.SaveChangesAsync();
        return (LaboratoryTestOperationResult.Success, ToDto(test));
    }

    public async Task<LaboratoryTestOperationResult> UpdateAsync(
        Guid id,
        UpdateLaboratoryTestRequest request)
    {
        var test = await _db.LaboratoryTests
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (test is null)
        {
            return LaboratoryTestOperationResult.NotFound;
        }

        var code = request.LoincCode.Trim();
        var name = request.Name.Trim();
        var duplicate = await _db.LaboratoryTests.AnyAsync(x =>
            x.Id != id && (x.LoincCode == code || x.Name == name));

        if (duplicate)
        {
            return LaboratoryTestOperationResult.Conflict;
        }

        test.LoincCode = code;
        test.Name = name;
        await _db.SaveChangesAsync();
        return LaboratoryTestOperationResult.Success;
    }

    public async Task<LaboratoryTestOperationResult> DeleteAsync(Guid id)
    {
        var test = await _db.LaboratoryTests
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (test is null)
        {
            return LaboratoryTestOperationResult.NotFound;
        }

        if (await _db.LaboratoryOrders.AnyAsync(x => x.LaboratoryTestId == id))
        {
            return LaboratoryTestOperationResult.InUse;
        }

        test.IsDeleted = true;
        await _db.SaveChangesAsync();
        return LaboratoryTestOperationResult.Success;
    }

    private static LaboratoryTestDto ToDto(LaboratoryTest test)
    {
        return new LaboratoryTestDto
        {
            Id = test.Id,
            LoincCode = test.LoincCode,
            Name = test.Name
        };
    }
}
