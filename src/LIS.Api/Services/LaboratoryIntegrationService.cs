using LIS.Api.Data;
using LIS.Api.Models;
using LIS.Contracts.Assignments;
using LIS.Contracts.History;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.EntityFrameworkCore;

namespace LIS.Api.Services;

public class LaboratoryIntegrationService
{
    private readonly LisDbContext _db;
    private readonly HisFhirClient _fhir;
    private readonly FhirJsonSerializer _serializer = new();

    public LaboratoryIntegrationService(
        LisDbContext db,
        HisFhirClient fhir)
    {
        _db = db;
        _fhir = fhir;
    }

    public async Task<List<LaboratoryAssignmentDto>> GetAssignmentsAsync()
    {
        var bundle = await _fhir.GetAsync<Bundle>("fhir/R5/ServiceRequest");
        var assignments = new List<LaboratoryAssignmentDto>();

        foreach (var request in bundle.Entry
            .Select(x => x.Resource)
            .OfType<ServiceRequest>())
        {
            assignments.Add(await BuildAssignmentAsync(request));
        }

        return assignments
            .OrderBy(x => x.IsCompleted)
            .ThenByDescending(x => x.OrderedAt)
            .ToList();
    }

    public async Task<LaboratoryAssignmentDto> SubmitResultAsync(
        Guid serviceRequestId,
        SubmitLaboratoryResultRequest request)
    {
        var serviceRequest = await _fhir.GetAsync<ServiceRequest>(
            $"fhir/R5/ServiceRequest/{serviceRequestId}");
        var assignment = await BuildAssignmentAsync(serviceRequest);

        if (assignment.IsCompleted)
        {
            throw new InvalidOperationException(
                "Этот анализ уже выполнен и доступен только для просмотра.");
        }

        var completedAt = request.CompletedAt == default
            ? DateTime.UtcNow
            : request.CompletedAt.ToUniversalTime();
        var observation = new Observation
        {
            Status = ObservationStatus.Final,
            Code = new CodeableConcept(
                "http://loinc.org",
                assignment.LoincCode,
                assignment.TestName),
            Subject = new ResourceReference(
                $"Patient/{assignment.PatientId}"),
            BasedOn =
            [
                new ResourceReference(
                    $"ServiceRequest/{assignment.ServiceRequestId}")
            ],
            Effective = new FhirDateTime(
                new DateTimeOffset(completedAt, TimeSpan.Zero)),
            Issued = new DateTimeOffset(completedAt, TimeSpan.Zero),
            Value = new FhirString(request.Value.Trim())
        };

        var created = await _fhir.CreateObservationAsync(observation);
        assignment.IsCompleted = true;
        assignment.ObservationId = ParseGuidId(created.Id, "Observation");
        assignment.ResultValue = (created.Value as FhirString)?.Value;
        assignment.CompletedAt = created.Issued?.UtcDateTime;

        await SaveHistoryIfMissingAsync(serviceRequest, created, assignment);
        return assignment;
    }

    public Task<List<PerformedAnalysisDto>> GetHistoryAsync()
    {
        return _db.PerformedAnalyses
            .AsNoTracking()
            .OrderByDescending(x => x.CompletedAt)
            .Select(x => new PerformedAnalysisDto
            {
                Id = x.Id,
                ServiceRequestId = x.ServiceRequestId,
                ObservationId = x.ObservationId,
                PatientFullName = x.PatientFullName,
                PatientBirthDate = x.PatientBirthDate,
                PractitionerFullName = x.PractitionerFullName,
                LoincCode = x.LoincCode,
                TestName = x.TestName,
                ResultValue = x.ResultValue,
                OrderedAt = x.OrderedAt,
                CompletedAt = x.CompletedAt
            })
            .ToListAsync();
    }

    private async Task<LaboratoryAssignmentDto> BuildAssignmentAsync(
        ServiceRequest request)
    {
        var serviceRequestId = ParseGuidId(request.Id, "ServiceRequest");
        var patientId = ParseIntReference(request.Subject?.Reference, "Patient");
        var practitionerId = ParseIntReference(
            request.Requester?.Reference,
            "Practitioner");
        var patient = await _fhir.GetAsync<Patient>(
            $"fhir/R5/Patient/{patientId}");
        var practitioner = await _fhir.GetAsync<Practitioner>(
            $"fhir/R5/Practitioner/{practitionerId}");
        var observations = await _fhir.GetAsync<Bundle>(
            "fhir/R5/Observation?based-on=" +
            Uri.EscapeDataString($"ServiceRequest/{serviceRequestId}"));
        var observation = observations.Entry
            .Select(x => x.Resource)
            .OfType<Observation>()
            .SingleOrDefault();
        var coding = request.Code?.Concept?.Coding.FirstOrDefault(x =>
            x.System == "http://loinc.org")
            ?? throw new InvalidOperationException(
                $"ServiceRequest {serviceRequestId} не содержит код LOINC.");

        var assignment = new LaboratoryAssignmentDto
        {
            ServiceRequestId = serviceRequestId,
            PatientId = patientId,
            PatientFullName = FullName(patient.Name.FirstOrDefault()),
            PatientBirthDate = ParseDate(patient.BirthDate),
            PractitionerId = practitionerId,
            PractitionerFullName = FullName(practitioner.Name.FirstOrDefault()),
            LoincCode = coding.Code ?? string.Empty,
            TestName = coding.Display ?? request.Code?.Concept?.Text ?? string.Empty,
            OrderedAt = request.AuthoredOnElement?
                .ToDateTimeOffset(TimeSpan.Zero).UtcDateTime
                ?? DateTime.MinValue,
            IsCompleted = observation is not null,
            ObservationId = observation is null
                ? null
                : ParseGuidId(observation.Id, "Observation"),
            ResultValue = (observation?.Value as FhirString)?.Value,
            CompletedAt = observation?.Issued?.UtcDateTime
        };

        if (observation is not null)
        {
            await SaveHistoryIfMissingAsync(request, observation, assignment);
        }

        return assignment;
    }

    private async System.Threading.Tasks.Task SaveHistoryIfMissingAsync(
        ServiceRequest request,
        Observation observation,
        LaboratoryAssignmentDto assignment)
    {
        if (await _db.PerformedAnalyses.AnyAsync(x =>
            x.ServiceRequestId == assignment.ServiceRequestId))
        {
            return;
        }

        _db.PerformedAnalyses.Add(new PerformedAnalysis
        {
            Id = Guid.NewGuid(),
            ServiceRequestId = assignment.ServiceRequestId,
            ObservationId = assignment.ObservationId!.Value,
            PatientId = assignment.PatientId,
            PatientFullName = assignment.PatientFullName,
            PatientBirthDate = assignment.PatientBirthDate,
            PractitionerId = assignment.PractitionerId,
            PractitionerFullName = assignment.PractitionerFullName,
            LoincCode = assignment.LoincCode,
            TestName = assignment.TestName,
            ResultValue = assignment.ResultValue ?? string.Empty,
            OrderedAt = assignment.OrderedAt,
            CompletedAt = assignment.CompletedAt ?? DateTime.UtcNow,
            SourceServiceRequestJson = _serializer.SerializeToString(request),
            ObservationJson = _serializer.SerializeToString(observation)
        });

        await _db.SaveChangesAsync();
    }

    private static Guid ParseGuidId(string? value, string resourceType)
    {
        return Guid.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException(
                $"{resourceType}.id имеет некорректный формат.");
    }

    private static int ParseIntReference(string? value, string resourceType)
    {
        var prefix = resourceType + "/";
        return value?.StartsWith(prefix, StringComparison.Ordinal) == true &&
            int.TryParse(value[prefix.Length..], out var id)
            ? id
            : throw new InvalidOperationException(
                $"Некорректная ссылка на {resourceType}.");
    }

    private static string FullName(HumanName? name)
    {
        return name is null
            ? string.Empty
            : string.Join(" ", new[] { name.Family }.Concat(name.Given)
                .Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    private static DateTime? ParseDate(string? value)
    {
        return DateTime.TryParse(value, out var date) ? date : null;
    }
}
