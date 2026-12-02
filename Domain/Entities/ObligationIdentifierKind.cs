namespace Domain.Entities;

// What extra, type-specific data an obligation type keeps per employee (e.g. GSM numbers for a phone fee).
// Add a new value (and its normalization in EmployeeObligationIdentifier) to support another kind.
public enum ObligationIdentifierKind
{
    None = 0,
    GsmNumber = 1
}
