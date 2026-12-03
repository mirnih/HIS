using System.ComponentModel.DataAnnotations;

namespace HIS.Api.Models;

public class ServiceAccount
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(64, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string ApiKeyHash { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<ServiceRefreshToken> RefreshTokens { get; set; } = [];
}
