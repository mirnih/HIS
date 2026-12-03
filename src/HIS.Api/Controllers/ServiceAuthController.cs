using HIS.Api.Services;
using HIS.Contracts.Auth;
using HIS.Contracts.ServiceAccounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HIS.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/service-auth")]
public class ServiceAuthController : ControllerBase
{
    private readonly ServiceAuthService _service;

    public ServiceAuthController(ServiceAuthService service)
    {
        _service = service;
    }

    [HttpPost("token")]
    public async Task<ActionResult<TokenPairDto>> ExchangeApiKey(
        ServiceTokenRequest request)
    {
        var tokens = await _service.ExchangeApiKeyAsync(request.ApiKey);
        return tokens is null ? Unauthorized() : Ok(tokens);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<TokenPairDto>> Refresh(
        RefreshTokenRequest request)
    {
        var tokens = await _service.RefreshAsync(request.RefreshToken);
        return tokens is null ? Unauthorized() : Ok(tokens);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenRequest request)
    {
        await _service.LogoutAsync(request.RefreshToken);
        return NoContent();
    }
}
