using HIS.Api.Security;
using HIS.Api.Services;
using HIS.Contracts.ServiceAccounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HIS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Route("api/service-accounts")]
public class ServiceAccountsController : ControllerBase
{
    private readonly ServiceAccountService _service;

    public ServiceAccountsController(ServiceAccountService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<ServiceAccountDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpPost]
    public async Task<ActionResult<ServiceAccountApiKeyDto>> Create(
        CreateServiceAccountRequest request)
    {
        var (result, account) = await _service.CreateAsync(
            request,
            User.GetAccountId(),
            User.Identity?.Name ?? "administrator");

        return result switch
        {
            ServiceAccountOperationResult.Conflict => Conflict(
                "Сервисный аккаунт с таким названием уже существует."),
            _ => CreatedAtAction(nameof(GetAll), account)
        };
    }

    [HttpPost("{id:guid}/rotate-api-key")]
    public async Task<ActionResult<ServiceAccountApiKeyDto>> RotateApiKey(
        Guid id)
    {
        var (result, account) = await _service.RotateApiKeyAsync(
            id,
            User.GetAccountId(),
            User.Identity?.Name ?? "administrator");

        return result == ServiceAccountOperationResult.NotFound
            ? NotFound()
            : Ok(account);
    }

    [HttpPut("{id:guid}/active")]
    public async Task<IActionResult> SetActive(
        Guid id,
        SetServiceAccountActiveRequest request)
    {
        var result = await _service.SetActiveAsync(
            id,
            request.IsActive,
            User.GetAccountId(),
            User.Identity?.Name ?? "administrator");

        return result == ServiceAccountOperationResult.NotFound
            ? NotFound()
            : NoContent();
    }
}
