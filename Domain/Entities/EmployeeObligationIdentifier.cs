using Domain.Infrastructure.Exceptions;

namespace Domain.Entities;

// An employee-specific value attached to an obligation type (e.g. one of the employee's GSM numbers
// for the GSM fee type). One employee can have many; a value belongs to at most one employee per type.
public class EmployeeObligationIdentifier
{
    public const int ValueMaxLength = 50;
    public const int LabelMaxLength = 100;

    public Guid Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public Guid ObligationTypeId { get; private set; }

    // Stored normalized (see Normalize) so that searching and uniqueness do not depend on formatting.
    public string Value { get; private set; } = null!;
    public string? Label { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private EmployeeObligationIdentifier() { }

    private EmployeeObligationIdentifier(Guid id, string userId, Guid obligationTypeId, string value, string? label, DateTime createdAt)
    {
        Id = id;
        UserId = userId;
        ObligationTypeId = obligationTypeId;
        Value = value;
        Label = label;
        CreatedAt = createdAt;
    }

    public static EmployeeObligationIdentifier Create(
        string userId,
        ObligationType obligationType,
        string value,
        string? label,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("User ID is required.");

        if (obligationType is null)
            throw new DomainException("Expense type is required.");

        if (obligationType.IsDeleted)
            throw new DomainException("Deleted expense types cannot be used.");

        if (obligationType.IdentifierKind == ObligationIdentifierKind.None)
            throw new DomainException("This expense type does not use employee identifiers.");

        string normalized = Normalize(obligationType.IdentifierKind, value)
                            ?? throw new DomainException(InvalidValueMessage(obligationType.IdentifierKind));

        return new EmployeeObligationIdentifier(
            Guid.NewGuid(),
            userId,
            obligationType.Id,
            normalized,
            ValidateLabel(label),
            createdAt);
    }

    public void ChangeLabel(string? label)
    {
        Label = ValidateLabel(label);
    }

    // Returns the canonical form of a full value, or null when it is not valid for the kind.
    public static string? Normalize(ObligationIdentifierKind kind, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return kind switch
        {
            ObligationIdentifierKind.GsmNumber => NormalizeGsm(value),
            _ => null
        };
    }

    // Canonical form of partial search input (e.g. "+359 88" -> "088"); never null.
    public static string NormalizeSearch(ObligationIdentifierKind kind, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return string.Empty;

        return kind == ObligationIdentifierKind.GsmNumber
            ? ToNationalGsmDigits(search)
            : search.Trim();
    }

    // Bulgarian numbers are stored in national form (0XXXXXXXXX): +359 / 00359 prefixes and
    // separators (spaces, dashes, dots, slashes, brackets) are removed.
    private static string? NormalizeGsm(string value)
    {
        string trimmed = value.Trim();

        if (trimmed.Any(c => !char.IsDigit(c) && !IsGsmSeparator(c) && c != '+'))
            return null;

        if (trimmed.LastIndexOf('+') > 0)
            return null;

        string digits = ToNationalGsmDigits(trimmed);

        return digits.Length is >= 6 and <= 15 ? digits : null;
    }

    private static string ToNationalGsmDigits(string value)
    {
        string trimmed = value.Trim();
        bool hasPlus = trimmed.StartsWith('+');
        string digits = new(trimmed.Where(char.IsDigit).ToArray());

        if (digits.StartsWith("00359", StringComparison.Ordinal))
            return "0" + digits[5..];

        // "359..." without "+" is treated as international only when it is a full-length number.
        if (digits.StartsWith("359", StringComparison.Ordinal) && (hasPlus || digits.Length == 12))
            return "0" + digits[3..];

        return digits;
    }

    private static bool IsGsmSeparator(char c) =>
        char.IsWhiteSpace(c) || c is '-' or '.' or '/' or '(' or ')';

    private static string InvalidValueMessage(ObligationIdentifierKind kind) =>
        kind == ObligationIdentifierKind.GsmNumber
            ? "Invalid GSM number. Use 6 to 15 digits, optionally with +359 and separators."
            : "Invalid value.";

    private static string? ValidateLabel(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return null;

        string trimmed = label.Trim();

        if (trimmed.Length > LabelMaxLength)
            throw new DomainException($"Label cannot be longer than {LabelMaxLength} characters.");

        return trimmed;
    }
}
