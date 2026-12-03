using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;

namespace LIS.Api.Services;

public class HisFhirClient
{
    private readonly HttpClient _http;
    private readonly ConnectionConfigurationService _configuration;
    private readonly HisTokenSession _session;
    private readonly FhirJsonSerializer _serializer = new();
    private readonly FhirJsonDeserializer _deserializer = new();

    public HisFhirClient(
        HttpClient http,
        ConnectionConfigurationService configuration,
        HisTokenSession session)
    {
        _http = http;
        _configuration = configuration;
        _session = session;
    }

    public async System.Threading.Tasks.Task TestAsync(
        string baseUrl,
        string apiKey)
    {
        baseUrl = ConnectionConfigurationService.NormalizeBaseUrl(baseUrl);
        var tokens = await ExchangeApiKeyAsync(baseUrl, apiKey.Trim());
        using var request = CreateRequest(
            HttpMethod.Get,
            $"{baseUrl}/api/integration/test-connection",
            tokens.AccessToken);
        using var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response);
        _session.Tokens = tokens;
    }

    public Task<T> GetAsync<T>(string relativeUrl) where T : Resource
    {
        return SendFhirAsync<T>(HttpMethod.Get, relativeUrl);
    }

    public Task<Observation> CreateObservationAsync(Observation observation)
    {
        return SendFhirAsync<Observation>(
            HttpMethod.Post,
            "fhir/R5/Observation",
            observation);
    }

    private async Task<T> SendFhirAsync<T>(
        HttpMethod method,
        string relativeUrl,
        Resource? body = null) where T : Resource
    {
        var credentials = await _configuration.GetCredentialsAsync()
            ?? throw new InvalidOperationException(
                "Подключение к HIS ещё не настроено.");

        var tokens = await EnsureTokensAsync(credentials);
        var response = await SendOnceAsync(
            method,
            credentials.BaseUrl,
            relativeUrl,
            tokens.AccessToken,
            body);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            response.Dispose();
            tokens = await RefreshOrExchangeAsync(credentials);
            response = await SendOnceAsync(
                method,
                credentials.BaseUrl,
                relativeUrl,
                tokens.AccessToken,
                body);
        }

        using (response)
        {
            await EnsureSuccessAsync(response);
            var json = await response.Content.ReadAsStringAsync();
            var resource = _deserializer.DeserializeResource(json);
            return resource as T
                ?? throw new InvalidOperationException(
                    $"HIS вернула {resource.TypeName} вместо {typeof(T).Name}.");
        }
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method,
        string baseUrl,
        string relativeUrl,
        string accessToken,
        Resource? body)
    {
        var request = CreateRequest(
            method,
            $"{baseUrl}/{relativeUrl.TrimStart('/')}",
            accessToken);

        if (body is not null)
        {
            request.Content = new StringContent(
                _serializer.SerializeToString(body),
                System.Text.Encoding.UTF8,
                "application/fhir+json");
        }

        return await _http.SendAsync(request);
    }

    private async Task<IntegrationTokenPair> EnsureTokensAsync(
        (string BaseUrl, string ApiKey) credentials)
    {
        if (_session.Tokens is not null &&
            _session.Tokens.AccessTokenExpiresAt > DateTime.UtcNow.AddSeconds(10))
        {
            return _session.Tokens;
        }

        await _session.Gate.WaitAsync();
        try
        {
            if (_session.Tokens is not null &&
                _session.Tokens.AccessTokenExpiresAt > DateTime.UtcNow.AddSeconds(10))
            {
                return _session.Tokens;
            }

            return await RefreshOrExchangeAsync(credentials);
        }
        finally
        {
            _session.Gate.Release();
        }
    }

    private async Task<IntegrationTokenPair> RefreshOrExchangeAsync(
        (string BaseUrl, string ApiKey) credentials)
    {
        if (_session.Tokens is not null &&
            _session.Tokens.RefreshTokenExpiresAt > DateTime.UtcNow)
        {
            using var response = await _http.PostAsJsonAsync(
                $"{credentials.BaseUrl}/api/service-auth/refresh",
                new { _session.Tokens.RefreshToken });

            if (response.IsSuccessStatusCode)
            {
                _session.Tokens = await response.Content
                    .ReadFromJsonAsync<IntegrationTokenPair>()
                    ?? throw new InvalidOperationException(
                        "HIS не вернула новую пару токенов.");
                return _session.Tokens;
            }
        }

        _session.Tokens = await ExchangeApiKeyAsync(
            credentials.BaseUrl,
            credentials.ApiKey);
        return _session.Tokens;
    }

    private async Task<IntegrationTokenPair> ExchangeApiKeyAsync(
        string baseUrl,
        string apiKey)
    {
        using var response = await _http.PostAsJsonAsync(
            $"{baseUrl}/api/service-auth/token",
            new { ApiKey = apiKey });
        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<IntegrationTokenPair>()
            ?? throw new InvalidOperationException(
                "HIS не вернула токены сервисного аккаунта.");
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url,
        string accessToken)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(
            "application/fhir+json"));
        return request;
    }

    private static async System.Threading.Tasks.Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException(
            $"HIS вернула HTTP {(int)response.StatusCode}: {body}");
    }
}
