using System.Security.Cryptography;
using HIS.Api.Data;
using HIS.Api.Models;
using HIS.Contracts.ServiceAccounts;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace HIS.Api.Services;

public class ServiceAccountService
{
    private const int ApiKeyWorkFactor = 12;

    private readonly HisDbContext _db;
    private readonly ServiceRefreshTokenService _refreshTokenService;
    private readonly AuditService _auditService;

    public ServiceAccountService(
        HisDbContext db,
        ServiceRefreshTokenService refreshTokenService,
        AuditService auditService)
    {
        _db = db;
        _refreshTokenService = refreshTokenService;
        _auditService = auditService;
    }

    public Task<List<ServiceAccountDto>> GetAllAsync()
    {
        return _db.ServiceAccounts
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new ServiceAccountDto
            {
                Id = x.Id,
                Name = x.Name,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();
    }

    public async Task<(
        ServiceAccountOperationResult Result,
        ServiceAccountApiKeyDto? Account)> CreateAsync(
            CreateServiceAccountRequest request,
            Guid actorAccountId,
            string actor)
    {
        var name = request.Name.Trim();

        if (await _db.ServiceAccounts.AnyAsync(x => x.Name == name))
        {
            return (ServiceAccountOperationResult.Conflict, null);
        }

        var now = DateTime.UtcNow;
        var accountId = Guid.NewGuid();
        var apiKey = GenerateApiKey(accountId, out var apiKeyHash);
        var account = new ServiceAccount
        {
            Id = accountId,
            Name = name,
            ApiKeyHash = apiKeyHash,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.ServiceAccounts.Add(account);
        _auditService.AddEvent(
            actorAccountId,
            actor,
            $"Создан сервисный аккаунт {name} с ролью LIS.");

        await _db.SaveChangesAsync();

        return (
            ServiceAccountOperationResult.Success,
            new ServiceAccountApiKeyDto
            {
                Account = ToDto(account),
                ApiKey = apiKey
            });
    }

    public async Task<(
        ServiceAccountOperationResult Result,
        ServiceAccountApiKeyDto? Account)> RotateApiKeyAsync(
            Guid id,
            Guid actorAccountId,
            string actor)
    {
        var account = await _db.ServiceAccounts.FindAsync(id);

        if (account is null)
        {
            return (ServiceAccountOperationResult.NotFound, null);
        }

        var apiKey = GenerateApiKey(account.Id, out var apiKeyHash);
        account.ApiKeyHash = apiKeyHash;
        account.UpdatedAt = DateTime.UtcNow;
        var revokedCount = await _refreshTokenService.RevokeAllAsync(id);

        _auditService.AddEvent(
            actorAccountId,
            actor,
            $"Заменён API key сервисного аккаунта {account.Name}; " +
            $"отозвано refresh tokens: {revokedCount}.");

        await _db.SaveChangesAsync();

        return (
            ServiceAccountOperationResult.Success,
            new ServiceAccountApiKeyDto
            {
                Account = ToDto(account),
                ApiKey = apiKey
            });
    }

    public async Task<ServiceAccountOperationResult> SetActiveAsync(
        Guid id,
        bool isActive,
        Guid actorAccountId,
        string actor)
    {
        var account = await _db.ServiceAccounts.FindAsync(id);

        if (account is null)
        {
            return ServiceAccountOperationResult.NotFound;
        }

        account.IsActive = isActive;
        account.UpdatedAt = DateTime.UtcNow;
        var revokedCount = isActive
            ? 0
            : await _refreshTokenService.RevokeAllAsync(id);

        _auditService.AddEvent(
            actorAccountId,
            actor,
            $"Сервисный аккаунт {account.Name} " +
            $"{(isActive ? "активирован" : "деактивирован")}; " +
            $"отозвано refresh tokens: {revokedCount}.");

        await _db.SaveChangesAsync();
        return ServiceAccountOperationResult.Success;
    }

    public static bool TryParseApiKey(
        string apiKey,
        out Guid accountId,
        out string secret)
    {
        accountId = Guid.Empty;
        secret = string.Empty;

        var value = apiKey.Trim();
        var separatorIndex = value.IndexOf('.');

        if (separatorIndex <= 0 || separatorIndex == value.Length - 1)
        {
            return false;
        }

        if (!Guid.TryParseExact(
                value[..separatorIndex],
                "N",
                out accountId))
        {
            return false;
        }

        secret = value[(separatorIndex + 1)..];
        return true;
    }

    public static bool VerifyApiKeySecret(
        string secret,
        string apiKeyHash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(secret, apiKeyHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }

    private static string GenerateApiKey(
        Guid accountId,
        out string apiKeyHash)
    {
        var secret = WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));

        apiKeyHash = BCrypt.Net.BCrypt.HashPassword(
            secret,
            workFactor: ApiKeyWorkFactor);

        return $"{accountId:N}.{secret}";
    }

    private static ServiceAccountDto ToDto(ServiceAccount account)
    {
        return new ServiceAccountDto
        {
            Id = account.Id,
            Name = account.Name,
            IsActive = account.IsActive,
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.UpdatedAt
        };
    }
}
