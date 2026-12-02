using Domain.Entities;
using Domain.Models.Obligations;

namespace Domain.Repositories.Obligations;

public interface IObligationIdentifierRepository
{
    // Identifiers of non-deleted types, optionally narrowed to one type / employee and to values containing
    // the search text (normalized per the type's kind, so "+359 88 1" finds "0881...").
    Task<IReadOnlyList<ObligationIdentifierItem>> GetAllAsync(
        Guid? obligationTypeId = null,
        string? userId = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<EmployeeObligationIdentifier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ObligationIdentifierItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // The employee that already owns the normalized value for the type, if any.
    Task<string?> GetOwnerUserIdAsync(Guid obligationTypeId, string normalizedValue, CancellationToken cancellationToken = default);

    Task<bool> AnyForTypeAsync(Guid obligationTypeId, CancellationToken cancellationToken = default);

    Task AddAsync(EmployeeObligationIdentifier identifier, CancellationToken cancellationToken = default);

    // Obligations that referenced the identifier keep its value snapshot. Returns false when not found.
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
