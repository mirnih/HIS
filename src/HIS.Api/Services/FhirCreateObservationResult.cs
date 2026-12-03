using Hl7.Fhir.Model;

namespace HIS.Api.Services;

public enum FhirCreateObservationStatus
{
    Success,
    Invalid,
    ServiceRequestNotFound,
    Conflict
}

public sealed record FhirCreateObservationResult(
    FhirCreateObservationStatus Status,
    Observation? Observation,
    string? Error);
