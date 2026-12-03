using LIS.Api.Data;
using LIS.Api.Models;
using LIS.Contracts.Setup;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace LIS.Api.Services;

public class ConnectionConfigurationService
{
    private readonly LisDbContext _db;
    private readonly IDataProtector _protector;

    public ConnectionConfigurationService(
        LisDbContext db,
        IDataProtectionProvider dataProtectionProvider)
    {
        _db = db;
        _protector = dataProtectionProvider.CreateProtector(
            "LIS.HisApiKey.v1");
    }

    public Task<LisConfiguration?> GetAsync()
    {
        return _db.Configurations.SingleOrDefaultAsync();
    }

    public async Task<(string BaseUrl, string ApiKey)?> GetCredentialsAsync()
    {
        var configuration = await GetAsync();
        if (configuration is null)
        {
            return null;
        }

        return (
            configuration.HisBaseUrl,
            _protector.Unprotect(configuration.ProtectedApiKey));
    }

    public async Task SaveAsync(SaveConnectionRequest request)
    {
        var configuration = await GetAsync();
        if (configuration is null)
        {
            configuration = new LisConfiguration();
            _db.Configurations.Add(configuration);
        }

        configuration.HisBaseUrl = NormalizeBaseUrl(request.HisBaseUrl);
        configuration.ProtectedApiKey = _protector.Protect(request.ApiKey.Trim());
        configuration.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public static string NormalizeBaseUrl(string baseUrl)
    {
        return baseUrl.Trim().TrimEnd('/');
    }
}
