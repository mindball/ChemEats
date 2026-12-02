using Shared.DTOs.Obligations;

namespace WebApp.Services.Obligations;

public interface IObligationIdentifierDataService
{
    Task<List<ObligationIdentifierDto>?> GetIdentifiersAsync(Guid? obligationTypeId = null, string? userId = null, string? search = null);

    // Returns the created identifier, or the server's error message when it was rejected.
    Task<(ObligationIdentifierDto? Created, string? Error)> CreateIdentifierAsync(CreateObligationIdentifierDto requestDto);

    Task<bool> DeleteIdentifierAsync(Guid identifierId);
}
