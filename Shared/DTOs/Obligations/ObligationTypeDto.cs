using Shared.Common.Enums;

namespace Shared.DTOs.Obligations;

public sealed record ObligationTypeDto(Guid Id, string Name, ObligationIdentifierKindDto IdentifierKind = ObligationIdentifierKindDto.None);
