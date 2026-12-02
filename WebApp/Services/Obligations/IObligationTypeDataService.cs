using Shared.Common.Enums;
using Shared.DTOs.Obligations;

namespace WebApp.Services.Obligations;

public interface IObligationTypeDataService
{
    Task<List<ObligationTypeDto>?> GetObligationTypesAsync();
    Task<ObligationTypeDto?> CreateObligationTypeAsync(string name, ObligationIdentifierKindDto identifierKind);
    Task<ObligationTypeDto?> RenameObligationTypeAsync(Guid obligationTypeId, string name, ObligationIdentifierKindDto identifierKind);
    Task<bool> DeleteObligationTypeAsync(Guid obligationTypeId);
}
