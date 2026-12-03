using System.ComponentModel.DataAnnotations;

namespace LIS.Api.Models;

public class PerformedAnalysis
{
    public Guid Id { get; set; }
    public Guid ServiceRequestId { get; set; }
    public Guid ObservationId { get; set; }
    public int PatientId { get; set; }

    [Required]
    [StringLength(160)]
    public string PatientFullName { get; set; } = string.Empty;

    public DateTime? PatientBirthDate { get; set; }
    public int PractitionerId { get; set; }

    [Required]
    [StringLength(160)]
    public string PractitionerFullName { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string LoincCode { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string TestName { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string ResultValue { get; set; } = string.Empty;

    public DateTime OrderedAt { get; set; }
    public DateTime CompletedAt { get; set; }

    [Required]
    public string SourceServiceRequestJson { get; set; } = string.Empty;

    [Required]
    public string ObservationJson { get; set; } = string.Empty;
}
