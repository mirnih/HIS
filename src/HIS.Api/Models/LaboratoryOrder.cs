using System.ComponentModel.DataAnnotations;

namespace HIS.Api.Models;

public class LaboratoryOrder
{
    public Guid Id { get; set; }

    public int MedicalRecordId { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;

    public Guid LaboratoryTestId { get; set; }

    public LaboratoryTest LaboratoryTest { get; set; } = null!;

    public int OrderedByMedicalWorkerId { get; set; }

    public MedicalWorker OrderedByMedicalWorker { get; set; } = null!;

    public DateTime OrderedAt { get; set; }

    [Required]
    [StringLength(32)]
    public string TestCodeSnapshot { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string TestNameSnapshot { get; set; } = string.Empty;

    public LaboratoryResult? Result { get; set; }
}
