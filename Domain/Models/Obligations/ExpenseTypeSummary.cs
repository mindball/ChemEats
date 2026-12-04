namespace Domain.Models.Obligations;

// TypeName is null for obligations created before expense types existed.
public sealed record ExpenseTypeSummary(
    string? TypeName,
    int UnpaidCount,
    decimal Amount
);
