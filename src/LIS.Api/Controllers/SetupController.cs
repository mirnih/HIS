using LIS.Api.Services;
using LIS.Contracts.Setup;
using Microsoft.AspNetCore.Mvc;

namespace LIS.Api.Controllers;

[ApiController]
[Route("api/setup")]
public class SetupController : ControllerBase
{
    private readonly ConnectionConfigurationService _configuration;
    private readonly HisFhirClient _his;

    public SetupController(
        ConnectionConfigurationService configuration,
        HisFhirClient his)
    {
        _configuration = configuration;
        _his = his;
    }

    [HttpGet]
    public async Task<ActionResult<ConnectionStatusDto>> GetStatus()
    {
        var configuration = await _configuration.GetAsync();
        if (configuration is null)
        {
            return Ok(new ConnectionStatusDto());
        }

        try
        {
            var credentials = await _configuration.GetCredentialsAsync();
            await _his.TestAsync(
                credentials!.Value.BaseUrl,
                credentials.Value.ApiKey);
            return Ok(new ConnectionStatusDto
            {
                IsConfigured = true,
                IsConnected = true,
                HisBaseUrl = configuration.HisBaseUrl
            });
        }
        catch (Exception exception)
        {
            return Ok(new ConnectionStatusDto
            {
                IsConfigured = true,
                HisBaseUrl = configuration.HisBaseUrl,
                Error = exception.Message
            });
        }
    }

    [HttpPost]
    public async Task<ActionResult<ConnectionStatusDto>> Save(
        SaveConnectionRequest request)
    {
        try
        {
            await _his.TestAsync(request.HisBaseUrl, request.ApiKey);
            await _configuration.SaveAsync(request);
            return Ok(new ConnectionStatusDto
            {
                IsConfigured = true,
                IsConnected = true,
                HisBaseUrl = ConnectionConfigurationService.NormalizeBaseUrl(
                    request.HisBaseUrl)
            });
        }
        catch (Exception exception)
        {
            return BadRequest(exception.Message);
        }
    }
}
