namespace LIS.Contracts.Assignments;

public class LaboratoryAssignmentDto
{
    public Guid ServiceRequestId { get; set; }
    public int PatientId { get; set; }
    public string PatientFullName { get; set; } = string.Empty;
    public DateTime? PatientBirthDate { get; set; }
    public int PractitionerId { get; set; }
    public string PractitionerFullName { get; set; } = string.Empty;
    public string LoincCode { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public DateTime OrderedAt { get; set; }
    public bool IsCompleted { get; set; }
    public Guid? ObservationId { get; set; }
    public string? ResultValue { get; set; }
    public DateTime? CompletedAt { get; set; }
}
