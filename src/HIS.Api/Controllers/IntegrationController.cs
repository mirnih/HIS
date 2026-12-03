using HIS.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HIS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Lis)]
[Route("api/integration")]
public class IntegrationController : ControllerBase
{
    [HttpGet("test-connection")]
    public IActionResult TestConnection()
    {
        return Ok(new { Connected = true, FhirVersion = "R5" });
    }
}
