using System.ComponentModel.DataAnnotations;

namespace HIS.Api.Models;

public class ServiceRefreshToken
{
    public Guid Id { get; set; }

    public Guid ServiceAccountId { get; set; }

    public ServiceAccount ServiceAccount { get; set; } = null!;

    [Required]
    [StringLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }
}
