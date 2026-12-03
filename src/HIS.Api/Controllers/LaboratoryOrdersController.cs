using HIS.Api.Security;
using HIS.Api.Services;
using HIS.Contracts.LaboratoryOrders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HIS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.MedicalWorker)]
[Route("api/medical-records/{medicalRecordId:int}/laboratory-orders")]
public class LaboratoryOrdersController : ControllerBase
{
    private readonly LaboratoryOrderService _service;

    public LaboratoryOrdersController(LaboratoryOrderService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<LaboratoryOrderDto>>> GetAll(
        int medicalRecordId)
    {
        var orders = await _service.GetAllAsync(medicalRecordId);
        return orders is null ? NotFound() : Ok(orders);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Doctor)]
    public async Task<ActionResult<List<LaboratoryOrderDto>>> Create(
        int medicalRecordId,
        CreateLaboratoryOrdersRequest request)
    {
        var (result, orders) = await _service.CreateAsync(
            medicalRecordId,
            request,
            User.GetMedicalWorkerId(),
            User.GetAccountId(),
            User.GetUsername());

        return result switch
        {
            LaboratoryOrderOperationResult.MedicalRecordNotFound => NotFound(),
            LaboratoryOrderOperationResult.MedicalWorkerNotFound => Unauthorized(),
            LaboratoryOrderOperationResult.LaboratoryTestNotFound => BadRequest(
                "Один или несколько анализов не найдены."),
            LaboratoryOrderOperationResult.DuplicateSelection => BadRequest(
                "Один анализ нельзя выбрать дважды в одном запросе."),
            _ => Ok(orders)
        };
    }
}
