using HIS.Api.Data;
using HIS.Api.Models;
using HIS.Contracts.Auth;
using Microsoft.EntityFrameworkCore;

namespace HIS.Api.Services;

public class ServiceAuthService
{
    private readonly HisDbContext _db;
    private readonly TokenService _tokenService;
    private readonly AuditService _auditService;

    public ServiceAuthService(
        HisDbContext db,
        TokenService tokenService,
        AuditService auditService)
    {
        _db = db;
        _tokenService = tokenService;
        _auditService = auditService;
    }

    public async Task<TokenPairDto?> ExchangeApiKeyAsync(string apiKey)
    {
        ServiceAccount? account = null;

        if (ServiceAccountService.TryParseApiKey(
                apiKey,
                out var accountId,
                out var secret))
        {
            account = await _db.ServiceAccounts.FindAsync(accountId);

            if (account is not null &&
                !ServiceAccountService.VerifyApiKeySecret(
                    secret,
                    account.ApiKeyHash))
            {
                account = null;
            }
        }

        if (account is null || !account.IsActive)
        {
            _auditService.AddEvent(
                null,
                "service-api-key",
                "Неуспешная аутентификация сервисного аккаунта.");
            await _db.SaveChangesAsync();
            return null;
        }

        var tokens = CreateTokenPair(account);
        _auditService.AddEvent(
            null,
            account.Name,
            "Сервисный аккаунт получил токены доступа.");
        await _db.SaveChangesAsync();
        return tokens;
    }

    public async Task<TokenPairDto?> RefreshAsync(string refreshToken)
    {
        var hash = _tokenService.HashRefreshToken(refreshToken);
        var storedToken = await _db.ServiceRefreshTokens
            .Include(x => x.ServiceAccount)
            .SingleOrDefaultAsync(x => x.TokenHash == hash);

        if (storedToken is null ||
            storedToken.RevokedAt is not null ||
            storedToken.ExpiresAt <= DateTime.UtcNow ||
            !storedToken.ServiceAccount.IsActive)
        {
            return null;
        }

        storedToken.RevokedAt = DateTime.UtcNow;
        var tokens = CreateTokenPair(storedToken.ServiceAccount);
        await _db.SaveChangesAsync();
        return tokens;
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var hash = _tokenService.HashRefreshToken(refreshToken);
        var storedToken = await _db.ServiceRefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == hash);

        if (storedToken is null || storedToken.RevokedAt is not null)
        {
            return;
        }

        storedToken.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private TokenPairDto CreateTokenPair(ServiceAccount account)
    {
        var accessToken = _tokenService.CreateAccessToken(account);
        var refreshToken = _tokenService.CreateRefreshToken();

        _db.ServiceRefreshTokens.Add(new ServiceRefreshToken
        {
            Id = Guid.NewGuid(),
            ServiceAccountId = account.Id,
            TokenHash = refreshToken.Hash,
            CreatedAt = refreshToken.CreatedAt,
            ExpiresAt = refreshToken.ExpiresAt
        });

        return new TokenPairDto
        {
            AccessToken = accessToken.Value,
            AccessTokenExpiresAt = accessToken.ExpiresAt,
            RefreshToken = refreshToken.Value,
            RefreshTokenExpiresAt = refreshToken.ExpiresAt
        };
    }
}
