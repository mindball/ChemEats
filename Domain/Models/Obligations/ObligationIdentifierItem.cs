using Domain.Entities;

namespace Domain.Models.Obligations;

public sealed record ObligationIdentifierItem(
    Guid Id,
    string UserId,
    string EmployeeName,
    Guid ObligationTypeId,
    string ObligationTypeName,
    ObligationIdentifierKind IdentifierKind,
    string Value,
    string? Label,
    DateTime CreatedAt
);
