using System.ComponentModel.DataAnnotations;

namespace HIS.Api.Models;

public class LaboratoryResult
{
    public Guid Id { get; set; }

    public Guid LaboratoryOrderId { get; set; }

    public LaboratoryOrder LaboratoryOrder { get; set; } = null!;

    public Guid ServiceAccountId { get; set; }

    public ServiceAccount ServiceAccount { get; set; } = null!;

    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string Value { get; set; } = string.Empty;

    public DateTime CompletedAt { get; set; }
}
