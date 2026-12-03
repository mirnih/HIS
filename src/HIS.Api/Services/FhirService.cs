using HIS.Api.Data;
using HIS.Api.Models;
using Hl7.Fhir.Model;
using Microsoft.EntityFrameworkCore;
using FhirAdministrativeGender = Hl7.Fhir.Model.AdministrativeGender;
using FhirPatient = Hl7.Fhir.Model.Patient;
using HisPatient = HIS.Api.Models.Patient;

namespace HIS.Api.Services;

public class FhirService
{
    private const string LoincSystem = "http://loinc.org";

    private readonly HisDbContext _db;
    private readonly AuditService _auditService;

    public FhirService(HisDbContext db, AuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<FhirPatient?> GetPatientAsync(int id)
    {
        var patient = await _db.Patients
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id);

        return patient is null ? null : ToFhirPatient(patient);
    }

    public async Task<Practitioner?> GetPractitionerAsync(int id)
    {
        var worker = await _db.MedicalWorkers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        return worker is null ? null : ToFhirPractitioner(worker);
    }

    public async Task<Bundle> SearchServiceRequestsAsync()
    {
        var orders = await ServiceRequestQuery()
            .OrderByDescending(x => x.OrderedAt)
            .ToListAsync();

        return ToSearchBundle(
            orders.Select(ToFhirServiceRequest),
            "ServiceRequest");
    }

    public async Task<ServiceRequest?> GetServiceRequestAsync(Guid id)
    {
        var order = await ServiceRequestQuery()
            .SingleOrDefaultAsync(x => x.Id == id);

        return order is null ? null : ToFhirServiceRequest(order);
    }

    public async Task<Bundle> SearchObservationsAsync(
        Guid? serviceRequestId)
    {
        var query = ObservationQuery();

        if (serviceRequestId.HasValue)
        {
            query = query.Where(x =>
                x.LaboratoryOrderId == serviceRequestId.Value);
        }

        var results = await query
            .OrderByDescending(x => x.CompletedAt)
            .ToListAsync();

        return ToSearchBundle(
            results.Select(ToFhirObservation),
            "Observation");
    }

    public async Task<Observation?> GetObservationAsync(Guid id)
    {
        var result = await ObservationQuery()
            .SingleOrDefaultAsync(x => x.Id == id);

        return result is null ? null : ToFhirObservation(result);
    }

    public async Task<FhirCreateObservationResult> CreateObservationAsync(
        Observation observation,
        Guid serviceAccountId,
        string actor)
    {
        if (observation.Status != ObservationStatus.Final)
        {
            return Invalid("Observation.status должен иметь значение final.");
        }

        if (observation.BasedOn.Count != 1 ||
            !TryReadGuidReference(
                observation.BasedOn[0].Reference,
                "ServiceRequest",
                out var orderId))
        {
            return Invalid(
                "Observation.basedOn должен содержать одну ссылку ServiceRequest/{id}.");
        }

        var order = await ServiceRequestQuery()
            .SingleOrDefaultAsync(x => x.Id == orderId);

        if (order is null)
        {
            return new FhirCreateObservationResult(
                FhirCreateObservationStatus.ServiceRequestNotFound,
                null,
                "Указанный ServiceRequest не найден.");
        }

        if (order.Result is not null)
        {
            return new FhirCreateObservationResult(
                FhirCreateObservationStatus.Conflict,
                ToFhirObservation(order.Result),
                "Для этого ServiceRequest результат уже зафиксирован.");
        }

        if (!TryReadIntReference(
                observation.Subject?.Reference,
                "Patient",
                out var patientId) ||
            patientId != order.MedicalRecord.PatientId)
        {
            return Invalid(
                "Observation.subject должен ссылаться на пациента из ServiceRequest.");
        }

        var coding = observation.Code?.Coding.FirstOrDefault(x =>
            x.System == LoincSystem);

        if (coding?.Code != order.TestCodeSnapshot)
        {
            return Invalid(
                "LOINC-код Observation не совпадает с назначенным анализом.");
        }

        if (observation.Value is not FhirString value ||
            string.IsNullOrWhiteSpace(value.Value) ||
            value.Value.Length > 128)
        {
            return Invalid(
                "Observation.valueString должен содержать от 1 до 128 символов.");
        }

        var completedAt = observation.Issued?.UtcDateTime
            ?? DateTime.UtcNow;
        var result = new LaboratoryResult
        {
            Id = Guid.NewGuid(),
            LaboratoryOrderId = order.Id,
            ServiceAccountId = serviceAccountId,
            Value = value.Value.Trim(),
            CompletedAt = completedAt
        };

        _db.LaboratoryResults.Add(result);
        _auditService.AddEvent(
            null,
            actor,
            $"Получен результат анализа {order.TestNameSnapshot} " +
            $"для ServiceRequest {order.Id}.");

        await _db.SaveChangesAsync();

        result.LaboratoryOrder = order;
        return new FhirCreateObservationResult(
            FhirCreateObservationStatus.Success,
            ToFhirObservation(result),
            null);
    }

    private IQueryable<LaboratoryOrder> ServiceRequestQuery()
    {
        return _db.LaboratoryOrders
            .AsNoTracking()
            .Include(x => x.MedicalRecord)
                .ThenInclude(x => x.Patient)
            .Include(x => x.OrderedByMedicalWorker)
            .Include(x => x.Result);
    }

    private IQueryable<LaboratoryResult> ObservationQuery()
    {
        return _db.LaboratoryResults
            .AsNoTracking()
            .Include(x => x.LaboratoryOrder)
                .ThenInclude(x => x.MedicalRecord)
            .Include(x => x.LaboratoryOrder)
                .ThenInclude(x => x.OrderedByMedicalWorker);
    }

    private static FhirPatient ToFhirPatient(HisPatient patient)
    {
        var given = new List<string> { patient.FirstName };
        if (!string.IsNullOrWhiteSpace(patient.MiddleName))
        {
            given.Add(patient.MiddleName);
        }

        return new FhirPatient
        {
            Id = patient.Id.ToString(),
            Active = true,
            Name =
            [
                new HumanName
                {
                    Family = patient.LastName,
                    Given = given
                }
            ],
            BirthDate = patient.BirthDate.ToString("yyyy-MM-dd"),
            Gender = patient.Gender switch
            {
                Contracts.Enums.AdministrativeGender.Male =>
                    FhirAdministrativeGender.Male,
                Contracts.Enums.AdministrativeGender.Female =>
                    FhirAdministrativeGender.Female,
                _ => FhirAdministrativeGender.Unknown
            }
        };
    }

    private static Practitioner ToFhirPractitioner(MedicalWorker worker)
    {
        return new Practitioner
        {
            Id = worker.Id.ToString(),
            Active = !worker.IsDeleted,
            Name =
            [
                new HumanName
                {
                    Family = worker.LastName,
                    Given = [worker.FirstName]
                }
            ]
        };
    }

    private static ServiceRequest ToFhirServiceRequest(
        LaboratoryOrder order)
    {
        return new ServiceRequest
        {
            Id = order.Id.ToString(),
            Status = order.Result is null
                ? RequestStatus.Active
                : RequestStatus.Completed,
            Intent = RequestIntent.Order,
            Code = new CodeableReference
            {
                Concept = new CodeableConcept(
                    LoincSystem,
                    order.TestCodeSnapshot,
                    order.TestNameSnapshot)
            },
            Subject = new ResourceReference(
                $"Patient/{order.MedicalRecord.PatientId}"),
            Requester = new ResourceReference(
                $"Practitioner/{order.OrderedByMedicalWorkerId}"),
            AuthoredOnElement = new FhirDateTime(
                new DateTimeOffset(order.OrderedAt, TimeSpan.Zero))
        };
    }

    private static Observation ToFhirObservation(LaboratoryResult result)
    {
        var order = result.LaboratoryOrder;
        return new Observation
        {
            Id = result.Id.ToString(),
            Status = ObservationStatus.Final,
            Code = new CodeableConcept(
                LoincSystem,
                order.TestCodeSnapshot,
                order.TestNameSnapshot),
            Subject = new ResourceReference(
                $"Patient/{order.MedicalRecord.PatientId}"),
            BasedOn =
            [
                new ResourceReference($"ServiceRequest/{order.Id}")
            ],
            Effective = new FhirDateTime(
                new DateTimeOffset(result.CompletedAt, TimeSpan.Zero)),
            Issued = new DateTimeOffset(result.CompletedAt, TimeSpan.Zero),
            Value = new FhirString(result.Value)
        };
    }

    private static Bundle ToSearchBundle(
        IEnumerable<Resource> resources,
        string resourceType)
    {
        var entries = resources.Select(resource => new Bundle.EntryComponent
        {
            FullUrl = $"{resourceType}/{resource.Id}",
            Resource = resource
        }).ToList();

        return new Bundle
        {
            Id = Guid.NewGuid().ToString(),
            Type = Bundle.BundleType.Searchset,
            Total = entries.Count,
            Entry = entries
        };
    }

    private static bool TryReadGuidReference(
        string? reference,
        string resourceType,
        out Guid id)
    {
        id = Guid.Empty;
        var prefix = resourceType + "/";
        return reference?.StartsWith(prefix, StringComparison.Ordinal) == true &&
            Guid.TryParse(reference[prefix.Length..], out id);
    }

    private static bool TryReadIntReference(
        string? reference,
        string resourceType,
        out int id)
    {
        id = 0;
        var prefix = resourceType + "/";
        return reference?.StartsWith(prefix, StringComparison.Ordinal) == true &&
            int.TryParse(reference[prefix.Length..], out id);
    }

    private static FhirCreateObservationResult Invalid(string error)
    {
        return new FhirCreateObservationResult(
            FhirCreateObservationStatus.Invalid,
            null,
            error);
    }
}
