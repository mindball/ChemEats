namespace Shared.DTOs.Obligations;

public sealed record CreateObligationIdentifierDto(string UserId, Guid ObligationTypeId, string Value, string? Label);
