using System.Net.Http.Json;
using Shared;
using Shared.DTOs.Obligations;

namespace WebApp.Services.Obligations;

public class ObligationIdentifierDataService : IObligationIdentifierDataService
{
    private readonly HttpClient _httpClient;

    public ObligationIdentifierDataService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<ObligationIdentifierDto>?> GetIdentifiersAsync(Guid? obligationTypeId = null, string? userId = null, string? search = null)
    {
        HttpResponseMessage response = await _httpClient.GetAsync(
            ApiRoutes.AdminObligationIdentifiers.List(obligationTypeId, userId, search));

        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<List<ObligationIdentifierDto>>() ?? [];
    }

    public async Task<(ObligationIdentifierDto? Created, string? Error)> CreateIdentifierAsync(CreateObligationIdentifierDto requestDto)
    {
        HttpResponseMessage response = await _httpClient.PostAsJsonAsync(ApiRoutes.AdminObligationIdentifiers.Base, requestDto);

        if (!response.IsSuccessStatusCode)
        {
            string error = await response.Content.ReadAsStringAsync();
            return (null, string.IsNullOrWhiteSpace(error) ? null : error.Trim('"'));
        }

        return (await response.Content.ReadFromJsonAsync<ObligationIdentifierDto>(), null);
    }

    public async Task<bool> DeleteIdentifierAsync(Guid identifierId)
    {
        HttpResponseMessage response = await _httpClient.DeleteAsync(ApiRoutes.AdminObligationIdentifiers.ById(identifierId));
        return response.IsSuccessStatusCode;
    }
}
