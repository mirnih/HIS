using System.ComponentModel.DataAnnotations;

namespace HIS.Contracts.LaboratoryOrders;

public class CreateLaboratoryOrdersRequest
{
    [Required]
    [MinLength(1)]
    public List<Guid> LaboratoryTestIds { get; set; } = [];
}
