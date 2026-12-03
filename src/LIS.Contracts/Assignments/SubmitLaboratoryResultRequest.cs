using System.ComponentModel.DataAnnotations;

namespace LIS.Contracts.Assignments;

public class SubmitLaboratoryResultRequest
{
    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string Value { get; set; } = string.Empty;

    public DateTime CompletedAt { get; set; }
}
