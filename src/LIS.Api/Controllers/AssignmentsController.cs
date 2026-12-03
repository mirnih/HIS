using LIS.Api.Services;
using LIS.Contracts.Assignments;
using Microsoft.AspNetCore.Mvc;

namespace LIS.Api.Controllers;

[ApiController]
[Route("api/assignments")]
public class AssignmentsController : ControllerBase
{
    private readonly LaboratoryIntegrationService _service;

    public AssignmentsController(LaboratoryIntegrationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<LaboratoryAssignmentDto>>> GetAll()
    {
        try
        {
            return Ok(await _service.GetAssignmentsAsync());
        }
        catch (Exception exception)
        {
            return BadRequest(exception.Message);
        }
    }

    [HttpPost("{serviceRequestId:guid}/result")]
    public async Task<ActionResult<LaboratoryAssignmentDto>> SubmitResult(
        Guid serviceRequestId,
        SubmitLaboratoryResultRequest request)
    {
        try
        {
            return Ok(await _service.SubmitResultAsync(
                serviceRequestId,
                request));
        }
        catch (Exception exception)
        {
            return BadRequest(exception.Message);
        }
    }
}
