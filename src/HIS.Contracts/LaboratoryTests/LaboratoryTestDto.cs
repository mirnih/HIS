namespace HIS.Contracts.LaboratoryTests;

public class LaboratoryTestDto
{
    public Guid Id { get; set; }
    public string LoincCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
