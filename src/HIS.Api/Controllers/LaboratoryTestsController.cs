using HIS.Api.Security;
using HIS.Api.Services;
using HIS.Contracts.LaboratoryTests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HIS.Api.Controllers;

[ApiController]
[Authorize(Roles = "Administrator,Doctor,Nurse,LaboratoryTechnician,Other")]
[Route("api/laboratory-tests")]
public class LaboratoryTestsController : ControllerBase
{
    private readonly LaboratoryTestService _service;

    public LaboratoryTestsController(LaboratoryTestService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<LaboratoryTestDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LaboratoryTestDto>> GetById(Guid id)
    {
        var test = await _service.GetByIdAsync(id);
        return test is null ? NotFound() : Ok(test);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Administrator)]
    public async Task<ActionResult<LaboratoryTestDto>> Create(
        CreateLaboratoryTestRequest request)
    {
        var (result, test) = await _service.CreateAsync(request);
        if (result == LaboratoryTestOperationResult.Conflict)
        {
            return Conflict("Анализ с таким LOINC-кодом или названием уже существует.");
        }

        return CreatedAtAction(nameof(GetById), new { id = test!.Id }, test);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Administrator)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateLaboratoryTestRequest request)
    {
        var result = await _service.UpdateAsync(id, request);
        return result switch
        {
            LaboratoryTestOperationResult.NotFound => NotFound(),
            LaboratoryTestOperationResult.Conflict => Conflict(
                "Анализ с таким LOINC-кодом или названием уже существует."),
            _ => NoContent()
        };
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Administrator)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _service.DeleteAsync(id);
        return result switch
        {
            LaboratoryTestOperationResult.NotFound => NotFound(),
            LaboratoryTestOperationResult.InUse => Conflict(
                "Анализ уже назначался и не может быть удалён."),
            _ => NoContent()
        };
    }
}
