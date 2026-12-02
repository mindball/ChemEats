using Shared.Common.Enums;

namespace Shared.DTOs.Obligations;

public sealed record ObligationIdentifierDto(
    Guid Id,
    string UserId,
    string EmployeeName,
    Guid ObligationTypeId,
    string ObligationTypeName,
    ObligationIdentifierKindDto IdentifierKind,
    string Value,
    string? Label,
    DateTime CreatedAt
);
