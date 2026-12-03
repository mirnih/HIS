using System.ComponentModel.DataAnnotations;

namespace LIS.Api.Models;

public class LisConfiguration
{
    public int Id { get; set; }

    [Required]
    [StringLength(256)]
    public string HisBaseUrl { get; set; } = string.Empty;

    [Required]
    public string ProtectedApiKey { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; }
}
