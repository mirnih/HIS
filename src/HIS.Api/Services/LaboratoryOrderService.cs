using HIS.Api.Data;
using HIS.Api.Models;
using HIS.Contracts.LaboratoryOrders;
using Microsoft.EntityFrameworkCore;

namespace HIS.Api.Services;

public class LaboratoryOrderService
{
    private readonly HisDbContext _db;
    private readonly AuditService _auditService;

    public LaboratoryOrderService(
        HisDbContext db,
        AuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<List<LaboratoryOrderDto>?> GetAllAsync(
        int medicalRecordId)
    {
        if (!await _db.MedicalRecords.AnyAsync(x => x.Id == medicalRecordId))
        {
            return null;
        }

        var orders = await _db.LaboratoryOrders
            .AsNoTracking()
            .Where(x => x.MedicalRecordId == medicalRecordId)
            .Include(x => x.OrderedByMedicalWorker)
            .Include(x => x.Result)
            .OrderByDescending(x => x.OrderedAt)
            .ThenBy(x => x.TestNameSnapshot)
            .ToListAsync();

        return orders.Select(ToDto).ToList();
    }

    public async Task<(
        LaboratoryOrderOperationResult Result,
        List<LaboratoryOrderDto>? Orders)> CreateAsync(
            int medicalRecordId,
            CreateLaboratoryOrdersRequest request,
            int medicalWorkerId,
            Guid actorAccountId,
            string actor)
    {
        if (!await _db.MedicalRecords.AnyAsync(x => x.Id == medicalRecordId))
        {
            return (LaboratoryOrderOperationResult.MedicalRecordNotFound, null);
        }

        var worker = await _db.MedicalWorkers
            .SingleOrDefaultAsync(x =>
                x.Id == medicalWorkerId && !x.IsDeleted);

        if (worker is null)
        {
            return (LaboratoryOrderOperationResult.MedicalWorkerNotFound, null);
        }

        var distinctIds = request.LaboratoryTestIds.Distinct().ToList();
        if (distinctIds.Count != request.LaboratoryTestIds.Count)
        {
            return (LaboratoryOrderOperationResult.DuplicateSelection, null);
        }

        var tests = await _db.LaboratoryTests
            .Where(x => distinctIds.Contains(x.Id) && !x.IsDeleted)
            .ToListAsync();

        if (tests.Count != distinctIds.Count)
        {
            return (LaboratoryOrderOperationResult.LaboratoryTestNotFound, null);
        }

        var now = DateTime.UtcNow;
        var orders = tests.Select(test => new LaboratoryOrder
        {
            Id = Guid.NewGuid(),
            MedicalRecordId = medicalRecordId,
            LaboratoryTestId = test.Id,
            OrderedByMedicalWorkerId = medicalWorkerId,
            OrderedAt = now,
            TestCodeSnapshot = test.LoincCode,
            TestNameSnapshot = test.Name
        }).ToList();

        _db.LaboratoryOrders.AddRange(orders);
        _auditService.AddEvent(
            actorAccountId,
            actor,
            $"В ЭМК {medicalRecordId} назначены анализы: " +
            string.Join(", ", orders.Select(x => x.TestNameSnapshot)) + ".");

        await _db.SaveChangesAsync();

        return (
            LaboratoryOrderOperationResult.Success,
            orders.Select(order => new LaboratoryOrderDto
            {
                Id = order.Id,
                LaboratoryTestId = order.LaboratoryTestId,
                LoincCode = order.TestCodeSnapshot,
                TestName = order.TestNameSnapshot,
                OrderedAt = order.OrderedAt,
                OrderedByMedicalWorkerId = worker.Id,
                OrderedByMedicalWorkerFullName =
                    worker.LastName + " " + worker.FirstName
            }).ToList());
    }

    public static LaboratoryOrderDto ToDto(LaboratoryOrder order)
    {
        return new LaboratoryOrderDto
        {
            Id = order.Id,
            LaboratoryTestId = order.LaboratoryTestId,
            LoincCode = order.TestCodeSnapshot,
            TestName = order.TestNameSnapshot,
            OrderedAt = order.OrderedAt,
            OrderedByMedicalWorkerId = order.OrderedByMedicalWorkerId,
            OrderedByMedicalWorkerFullName =
                order.OrderedByMedicalWorker.LastName + " " +
                order.OrderedByMedicalWorker.FirstName,
            Result = order.Result == null
                ? null
                : new LaboratoryResultDto
                {
                    Id = order.Result.Id,
                    Value = order.Result.Value,
                    CompletedAt = order.Result.CompletedAt
                }
        };
    }
}
