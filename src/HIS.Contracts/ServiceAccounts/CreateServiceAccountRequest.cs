using System.ComponentModel.DataAnnotations;

namespace HIS.Contracts.ServiceAccounts;

public class CreateServiceAccountRequest
{
    [Required]
    [StringLength(64, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;
}
