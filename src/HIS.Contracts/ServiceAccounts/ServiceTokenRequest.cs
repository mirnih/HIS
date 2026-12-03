using System.ComponentModel.DataAnnotations;

namespace HIS.Contracts.ServiceAccounts;

public class ServiceTokenRequest
{
    [Required]
    public string ApiKey { get; set; } = string.Empty;
}
