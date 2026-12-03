using System.Net.Http.Json;
using LIS.Contracts.Assignments;
using LIS.Contracts.History;
using LIS.Contracts.Setup;

namespace LIS.Client.Services;

public class LisApiClient
{
    private readonly HttpClient _http;

    public LisApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ConnectionStatusDto> GetConnectionStatusAsync()
    {
        return await _http.GetFromJsonAsync<ConnectionStatusDto>("api/setup")
            ?? new ConnectionStatusDto();
    }

    public async Task<ConnectionStatusDto> SaveConnectionAsync(
        SaveConnectionRequest request)
    {
        using var response = await _http.PostAsJsonAsync("api/setup", request);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<ConnectionStatusDto>()
            ?? throw new InvalidOperationException(
                "LIS.Api не вернула состояние подключения.");
    }

    public async Task<List<LaboratoryAssignmentDto>> GetAssignmentsAsync()
    {
        using var response = await _http.GetAsync("api/assignments");
        await EnsureSuccessAsync(response);
        return await response.Content
            .ReadFromJsonAsync<List<LaboratoryAssignmentDto>>() ?? [];
    }

    public async Task<LaboratoryAssignmentDto> SubmitResultAsync(
        Guid serviceRequestId,
        SubmitLaboratoryResultRequest request)
    {
        using var response = await _http.PostAsJsonAsync(
            $"api/assignments/{serviceRequestId}/result",
            request);
        await EnsureSuccessAsync(response);
        return await response.Content
            .ReadFromJsonAsync<LaboratoryAssignmentDto>()
            ?? throw new InvalidOperationException(
                "LIS.Api не вернула результат анализа.");
    }

    public async Task<List<PerformedAnalysisDto>> GetHistoryAsync()
    {
        using var response = await _http.GetAsync("api/history");
        await EnsureSuccessAsync(response);
        return await response.Content
            .ReadFromJsonAsync<List<PerformedAnalysisDto>>() ?? [];
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException(
            string.IsNullOrWhiteSpace(message)
                ? $"Ошибка LIS.Api: {(int)response.StatusCode}."
                : message.Trim('"'));
    }
}
