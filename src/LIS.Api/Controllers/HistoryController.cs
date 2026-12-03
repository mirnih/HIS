using LIS.Api.Services;
using LIS.Contracts.History;
using Microsoft.AspNetCore.Mvc;

namespace LIS.Api.Controllers;

[ApiController]
[Route("api/history")]
public class HistoryController : ControllerBase
{
    private readonly LaboratoryIntegrationService _service;

    public HistoryController(LaboratoryIntegrationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<PerformedAnalysisDto>>> GetAll()
    {
        return Ok(await _service.GetHistoryAsync());
    }
}
