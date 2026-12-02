using ChemEats.Tests.TestInfrastructure;
using Domain.Entities;
using Domain.Infrastructure.Exceptions;

namespace ChemEats.Tests.Domain.Entities;

public class EmployeeObligationIdentifierTests
{
    private readonly ObligationType _gsmFee = TestDataFactory.CreateGsmObligationType();

    [Theory]
    [InlineData("0888123456", "0888123456")]
    [InlineData("0888 123 456", "0888123456")]
    [InlineData("+359 888 123 456", "0888123456")]
    [InlineData("+359888123456", "0888123456")]
    [InlineData("00359 888-123-456", "0888123456")]
    [InlineData("359888123456", "0888123456")]
    [InlineData("(02) 123/45.67", "021234567")]
    public void Normalize_WhenGsmNumberIsValid_ShouldReturnNationalDigits(string input, string expected)
    {
        Assert.Equal(expected, EmployeeObligationIdentifier.Normalize(ObligationIdentifierKind.GsmNumber, input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("0888 12a 456")]
    [InlineData("0888+123456")]
    [InlineData("1234567890123456")]
    public void Normalize_WhenGsmNumberIsInvalid_ShouldReturnNull(string input)
    {
        Assert.Null(EmployeeObligationIdentifier.Normalize(ObligationIdentifierKind.GsmNumber, input));
    }

    [Theory]
    [InlineData("+359 88", "088")]
    [InlineData("00359 87", "087")]
    [InlineData("123 45", "12345")]
    [InlineData("  ", "")]
    public void NormalizeSearch_WhenGsm_ShouldConvertPartialInputToStoredForm(string input, string expected)
    {
        Assert.Equal(expected, EmployeeObligationIdentifier.NormalizeSearch(ObligationIdentifierKind.GsmNumber, input));
    }

    [Fact]
    public void Create_WhenValid_ShouldStoreNormalizedValueAndTrimmedLabel()
    {
        EmployeeObligationIdentifier identifier = EmployeeObligationIdentifier.Create(
            "user-1", _gsmFee, "+359 888 123 456", "  Service phone ", DateTime.Now);

        Assert.NotEqual(Guid.Empty, identifier.Id);
        Assert.Equal("user-1", identifier.UserId);
        Assert.Equal(_gsmFee.Id, identifier.ObligationTypeId);
        Assert.Equal("0888123456", identifier.Value);
        Assert.Equal("Service phone", identifier.Label);
    }

    [Fact]
    public void Create_WhenTypeDoesNotUseIdentifiers_ShouldThrowDomainException()
    {
        ObligationType toner = TestDataFactory.CreateObligationType();

        Assert.Throws<DomainException>(() =>
            EmployeeObligationIdentifier.Create("user-1", toner, "0888123456", null, DateTime.Now));
    }

    [Fact]
    public void Create_WhenNumberIsInvalid_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            EmployeeObligationIdentifier.Create("user-1", _gsmFee, "abc", null, DateTime.Now));
    }

    [Fact]
    public void Create_WhenTypeIsDeleted_ShouldThrowDomainException()
    {
        _gsmFee.SoftDelete();

        Assert.Throws<DomainException>(() =>
            EmployeeObligationIdentifier.Create("user-1", _gsmFee, "0888123456", null, DateTime.Now));
    }

    [Fact]
    public void ObligationCreate_WhenIdentifierBelongsToEmployeeAndType_ShouldSnapshotValue()
    {
        EmployeeObligationIdentifier number = TestDataFactory.CreateGsmNumber("user-1", _gsmFee);

        OtherObligation obligation = OtherObligation.Create("user-1", _gsmFee, 20m, DateTime.Today, DateTime.Now, "admin-id", number);

        Assert.Equal(number.Id, obligation.IdentifierId);
        Assert.Equal("0888123456", obligation.IdentifierValue);
    }

    [Fact]
    public void ObligationCreate_WhenIdentifierBelongsToAnotherEmployee_ShouldThrowDomainException()
    {
        EmployeeObligationIdentifier number = TestDataFactory.CreateGsmNumber("user-2", _gsmFee);

        Assert.Throws<DomainException>(() =>
            OtherObligation.Create("user-1", _gsmFee, 20m, DateTime.Today, DateTime.Now, "admin-id", number));
    }

    [Fact]
    public void ObligationCreate_WhenIdentifierBelongsToAnotherType_ShouldThrowDomainException()
    {
        ObligationType otherGsmType = TestDataFactory.CreateGsmObligationType("Internet");
        EmployeeObligationIdentifier number = TestDataFactory.CreateGsmNumber("user-1", otherGsmType);

        Assert.Throws<DomainException>(() =>
            OtherObligation.Create("user-1", _gsmFee, 20m, DateTime.Today, DateTime.Now, "admin-id", number));
    }

    [Fact]
    public void DetachIdentifier_WhenObligationIsPaid_ShouldKeepValueSnapshot()
    {
        EmployeeObligationIdentifier number = TestDataFactory.CreateGsmNumber("user-1", _gsmFee);
        OtherObligation obligation = OtherObligation.Create("user-1", _gsmFee, 20m, DateTime.Today, DateTime.Now, "admin-id", number);
        obligation.MarkAsPaid(DateTime.Now, "admin-id");

        obligation.DetachIdentifier();

        Assert.Null(obligation.IdentifierId);
        Assert.Equal("0888123456", obligation.IdentifierValue);
    }

    [Fact]
    public void ChangeIdentifierKind_WhenTypeIsDeleted_ShouldThrowDomainException()
    {
        ObligationType type = TestDataFactory.CreateObligationType();
        type.SoftDelete();

        Assert.Throws<DomainException>(() => type.ChangeIdentifierKind(ObligationIdentifierKind.GsmNumber));
    }
}
