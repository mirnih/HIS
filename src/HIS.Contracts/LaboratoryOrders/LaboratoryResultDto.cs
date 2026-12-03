namespace HIS.Contracts.LaboratoryOrders;

public class LaboratoryResultDto
{
    public Guid Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public DateTime CompletedAt { get; set; }
}
