using Shared.Common.Enums;

namespace Shared.DTOs.Obligations;

// Used for both creating and renaming an expense type.
public sealed record SaveObligationTypeDto(string Name, ObligationIdentifierKindDto IdentifierKind = ObligationIdentifierKindDto.None);
