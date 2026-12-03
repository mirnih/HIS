namespace HIS.Contracts.LaboratoryOrders;

public class LaboratoryOrderDto
{
    public Guid Id { get; set; }
    public Guid LaboratoryTestId { get; set; }
    public string LoincCode { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public DateTime OrderedAt { get; set; }
    public int OrderedByMedicalWorkerId { get; set; }
    public string OrderedByMedicalWorkerFullName { get; set; } = string.Empty;
    public LaboratoryResultDto? Result { get; set; }
}
