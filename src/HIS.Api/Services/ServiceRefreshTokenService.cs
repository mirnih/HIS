using HIS.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HIS.Api.Services;

public class ServiceRefreshTokenService
{
    private readonly HisDbContext _db;

    public ServiceRefreshTokenService(HisDbContext db)
    {
        _db = db;
    }

    public async Task<int> RevokeAllAsync(Guid serviceAccountId)
    {
        var now = DateTime.UtcNow;
        var tokens = await _db.ServiceRefreshTokens
            .Where(x =>
                x.ServiceAccountId == serviceAccountId &&
                x.RevokedAt == null &&
                x.ExpiresAt > now)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = now;
        }

        return tokens.Count;
    }
}
