using Shared.DTOs.Orders;

namespace WebApp.Pages.AdminPanel;

// One column per expense type that somebody owes; shared by the outstanding summary and its printable report.
public static class ExpenseTypeColumns
{
    public static List<string?> GetTypeNames(IEnumerable<EmployeeOutstandingSummaryDto>? summaries) =>
        (summaries ?? [])
            .SelectMany(summary => summary.OtherByType ?? [])
            .Select(expense => expense.TypeName)
            .Distinct()
            .OrderBy(name => name is null)
            .ThenBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public static ExpenseTypeSummaryDto? Find(EmployeeOutstandingSummaryDto summary, string? typeName) =>
        summary.OtherByType?.FirstOrDefault(expense => expense.TypeName == typeName);

    public static decimal Total(IEnumerable<EmployeeOutstandingSummaryDto>? summaries, string? typeName) =>
        (summaries ?? []).Sum(summary => Find(summary, typeName)?.Amount ?? 0m);
}
