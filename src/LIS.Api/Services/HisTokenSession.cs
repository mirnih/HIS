namespace LIS.Api.Services;

public class HisTokenSession
{
    public IntegrationTokenPair? Tokens { get; set; }
    public SemaphoreSlim Gate { get; } = new(1, 1);
}

public class IntegrationTokenPair
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAt { get; set; }
}
