using HIS.Api.Security;
using HIS.Api.Services;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HIS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Lis)]
[Route("fhir/R5")]
public class FhirController : ControllerBase
{
    private readonly FhirService _service;
    private readonly FhirJsonSerializer _serializer = new();
    private readonly FhirJsonDeserializer _deserializer = new();

    public FhirController(FhirService service)
    {
        _service = service;
    }

    [HttpGet("Patient/{id:int}")]
    public async Task<IActionResult> GetPatient(int id)
    {
        var resource = await _service.GetPatientAsync(id);
        return resource is null
            ? FhirError(404, "not-found", "Patient не найден.")
            : Fhir(resource);
    }

    [HttpGet("Practitioner/{id:int}")]
    public async Task<IActionResult> GetPractitioner(int id)
    {
        var resource = await _service.GetPractitionerAsync(id);
        return resource is null
            ? FhirError(404, "not-found", "Practitioner не найден.")
            : Fhir(resource);
    }

    [HttpGet("ServiceRequest")]
    public async Task<IActionResult> SearchServiceRequests()
    {
        return Fhir(await _service.SearchServiceRequestsAsync());
    }

    [HttpGet("ServiceRequest/{id:guid}")]
    public async Task<IActionResult> GetServiceRequest(Guid id)
    {
        var resource = await _service.GetServiceRequestAsync(id);
        return resource is null
            ? FhirError(404, "not-found", "ServiceRequest не найден.")
            : Fhir(resource);
    }

    [HttpGet("Observation")]
    public async Task<IActionResult> SearchObservations(
        [FromQuery(Name = "based-on")] string? basedOn)
    {
        Guid? serviceRequestId = null;
        if (!string.IsNullOrWhiteSpace(basedOn))
        {
            const string prefix = "ServiceRequest/";
            if (!basedOn.StartsWith(prefix, StringComparison.Ordinal) ||
                !Guid.TryParse(basedOn[prefix.Length..], out var parsedId))
            {
                return FhirError(
                    400,
                    "invalid",
                    "Параметр based-on должен иметь вид ServiceRequest/{id}.");
            }

            serviceRequestId = parsedId;
        }

        return Fhir(await _service.SearchObservationsAsync(serviceRequestId));
    }

    [HttpGet("Observation/{id:guid}")]
    public async Task<IActionResult> GetObservation(Guid id)
    {
        var resource = await _service.GetObservationAsync(id);
        return resource is null
            ? FhirError(404, "not-found", "Observation не найден.")
            : Fhir(resource);
    }

    [HttpPost("Observation")]
    [Consumes("application/fhir+json", "application/json")]
    public async Task<IActionResult> CreateObservation()
    {
        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync();

        Resource resource;
        try
        {
            resource = _deserializer.DeserializeResource(json);
        }
        catch (Exception)
        {
            return FhirError(400, "invalid", "Некорректный FHIR JSON.");
        }

        if (resource is not Observation observation)
        {
            return FhirError(
                400,
                "invalid",
                "Ожидается ресурс Observation.");
        }

        var result = await _service.CreateObservationAsync(
            observation,
            User.GetAccountId(),
            User.GetUsername());

        return result.Status switch
        {
            FhirCreateObservationStatus.Success =>
                Fhir(result.Observation!, 201),
            FhirCreateObservationStatus.ServiceRequestNotFound =>
                FhirError(404, "not-found", result.Error!),
            FhirCreateObservationStatus.Conflict =>
                FhirError(409, "conflict", result.Error!),
            _ => FhirError(422, "invalid", result.Error!)
        };
    }

    private ContentResult Fhir(Resource resource, int statusCode = 200)
    {
        return new ContentResult
        {
            Content = _serializer.SerializeToString(resource),
            ContentType = "application/fhir+json; charset=utf-8",
            StatusCode = statusCode
        };
    }

    private ContentResult FhirError(
        int statusCode,
        string code,
        string diagnostics)
    {
        var outcome = new OperationOutcome
        {
            Issue =
            [
                new OperationOutcome.IssueComponent
                {
                    Severity = OperationOutcome.IssueSeverity.Error,
                    Code = Enum.TryParse<OperationOutcome.IssueType>(
                        code.Replace("-", string.Empty),
                        true,
                        out var issueType)
                        ? issueType
                        : OperationOutcome.IssueType.Invalid,
                    Diagnostics = diagnostics
                }
            ]
        };

        return Fhir(outcome, statusCode);
    }
}
