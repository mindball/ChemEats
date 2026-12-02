using Domain;
using Domain.Entities;
using Domain.Models.Obligations;
using Domain.Repositories.Obligations;
using Microsoft.EntityFrameworkCore;

namespace Services.Repositories.Obligations;

public class ObligationIdentifierRepository : IObligationIdentifierRepository
{
    private readonly AppDbContext _dbContext;

    public ObligationIdentifierRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    #region Base Query

    // Joining ObligationTypes applies its soft-delete filter, so identifiers of deleted types are hidden.
    // Filters are applied to the entity before the projection: EF cannot translate filters on the record.
    private IQueryable<ObligationIdentifierItem> BuildBaseQuery(Guid? id = null, Guid? obligationTypeId = null, string? userId = null)
    {
        IQueryable<EmployeeObligationIdentifier> identifiers = _dbContext.EmployeeObligationIdentifiers.AsNoTracking();

        if (id.HasValue)
            identifiers = identifiers.Where(i => i.Id == id.Value);

        if (obligationTypeId.HasValue)
            identifiers = identifiers.Where(i => i.ObligationTypeId == obligationTypeId.Value);

        if (!string.IsNullOrWhiteSpace(userId))
            identifiers = identifiers.Where(i => i.UserId == userId);

        return
        from i in identifiers
        join type in _dbContext.ObligationTypes.AsNoTracking()
            on i.ObligationTypeId equals type.Id
        join user in _dbContext.Users.AsNoTracking()
            on i.UserId equals user.Id
        select new ObligationIdentifierItem(
            i.Id,
            i.UserId,
            user.FullName,
            i.ObligationTypeId,
            type.Name,
            type.IdentifierKind,
            i.Value,
            i.Label,
            i.CreatedAt);
    }

    #endregion

    #region Queries

    public async Task<IReadOnlyList<ObligationIdentifierItem>> GetAllAsync(
        Guid? obligationTypeId = null,
        string? userId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        List<ObligationIdentifierItem> items = await BuildBaseQuery(obligationTypeId: obligationTypeId, userId: userId)
            .ToListAsync(cancellationToken);

        // Filtered and sorted in memory: the search is normalized per kind, and Firebird and SQLite
        // collations differ. The table holds at most a few hundred rows.
        if (!string.IsNullOrWhiteSpace(search))
        {
            items = items
                .Where(x => MatchesSearch(x, search))
                .ToList();
        }

        return items
            .OrderBy(x => x.EmployeeName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.ObligationTypeName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.Value, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<ObligationIdentifierItem?> GetItemByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await BuildBaseQuery(id: id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<EmployeeObligationIdentifier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.EmployeeObligationIdentifiers
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<string?> GetOwnerUserIdAsync(Guid obligationTypeId, string normalizedValue, CancellationToken cancellationToken = default)
    {
        return await _dbContext.EmployeeObligationIdentifiers
            .AsNoTracking()
            .Where(i => i.ObligationTypeId == obligationTypeId && i.Value == normalizedValue)
            .Select(i => i.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> AnyForTypeAsync(Guid obligationTypeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.EmployeeObligationIdentifiers
            .AsNoTracking()
            .AnyAsync(i => i.ObligationTypeId == obligationTypeId, cancellationToken);
    }

    private static bool MatchesSearch(ObligationIdentifierItem item, string search)
    {
        string normalizedSearch = EmployeeObligationIdentifier.NormalizeSearch(item.IdentifierKind, search);

        if (normalizedSearch.Length > 0 && item.Value.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
            return true;

        string trimmed = search.Trim();

        return item.EmployeeName.Contains(trimmed, StringComparison.CurrentCultureIgnoreCase)
               || (item.Label?.Contains(trimmed, StringComparison.CurrentCultureIgnoreCase) ?? false);
    }

    #endregion

    #region CRUD

    public async Task AddAsync(EmployeeObligationIdentifier identifier, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(identifier);

        bool userExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == identifier.UserId, cancellationToken);

        if (!userExists)
            throw new ArgumentException($"User with id '{identifier.UserId}' does not exist.");

        await _dbContext.EmployeeObligationIdentifiers.AddAsync(identifier, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EmployeeObligationIdentifier? identifier = await _dbContext.EmployeeObligationIdentifiers
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (identifier is null)
            return false;

        // Cleared explicitly (including soft-deleted rows) instead of relying on the FK's ON DELETE SET NULL,
        // which the SQLite test provider and tracked entities would not reflect.
        List<OtherObligation> referencing = await _dbContext.OtherObligations
            .IgnoreQueryFilters()
            .Where(o => o.IdentifierId == id)
            .ToListAsync(cancellationToken);

        foreach (OtherObligation obligation in referencing)
        {
            cancellationToken.ThrowIfCancellationRequested();
            obligation.DetachIdentifier();
        }

        _dbContext.EmployeeObligationIdentifiers.Remove(identifier);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    #endregion
}
