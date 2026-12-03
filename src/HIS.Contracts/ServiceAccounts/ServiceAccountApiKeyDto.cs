namespace HIS.Contracts.ServiceAccounts;

public class ServiceAccountApiKeyDto
{
    public ServiceAccountDto Account { get; set; } = new();
    public string ApiKey { get; set; } = string.Empty;
}
