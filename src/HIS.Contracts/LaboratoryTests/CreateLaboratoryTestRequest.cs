using System.ComponentModel.DataAnnotations;

namespace HIS.Contracts.LaboratoryTests;

public class CreateLaboratoryTestRequest
{
    [Required]
    [StringLength(32, MinimumLength = 3)]
    public string LoincCode { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;
}
