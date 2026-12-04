namespace Shared.DTOs.Orders;

public sealed record ExpenseTypeSummaryDto(
    string? TypeName,               // Null for obligations created before expense types existed
    int UnpaidCount,
    decimal Amount
);
