namespace LIS.Contracts.Setup;

public class ConnectionStatusDto
{
    public bool IsConfigured { get; set; }
    public bool IsConnected { get; set; }
    public string HisBaseUrl { get; set; } = string.Empty;
    public string? Error { get; set; }
}
