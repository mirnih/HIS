using System.ComponentModel.DataAnnotations;

namespace HIS.Api.Models;

public class LaboratoryTest
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(32, MinimumLength = 3)]
    public string LoincCode { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
}
