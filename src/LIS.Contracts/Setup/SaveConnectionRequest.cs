using System.ComponentModel.DataAnnotations;

namespace LIS.Contracts.Setup;

public class SaveConnectionRequest
{
    [Required]
    [Url]
    [StringLength(256)]
    public string HisBaseUrl { get; set; } = string.Empty;

    [Required]
    public string ApiKey { get; set; } = string.Empty;
}
