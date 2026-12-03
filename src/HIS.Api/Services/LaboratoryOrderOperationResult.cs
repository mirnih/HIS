namespace HIS.Api.Services;

public enum LaboratoryOrderOperationResult
{
    Success,
    MedicalRecordNotFound,
    MedicalWorkerNotFound,
    LaboratoryTestNotFound,
    DuplicateSelection
}
