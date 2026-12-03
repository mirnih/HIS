namespace LIS.Contracts.History;

public class PerformedAnalysisDto
{
    public Guid Id { get; set; }
    public Guid ServiceRequestId { get; set; }
    public Guid ObservationId { get; set; }
    public string PatientFullName { get; set; } = string.Empty;
    public DateTime? PatientBirthDate { get; set; }
    public string PractitionerFullName { get; set; } = string.Empty;
    public string LoincCode { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public string ResultValue { get; set; } = string.Empty;
    public DateTime OrderedAt { get; set; }
    public DateTime CompletedAt { get; set; }
}
