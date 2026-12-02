using ChemEats.Tests.TestInfrastructure;
using Moq;
using Shared.Common.Enums;
using Shared.DTOs.Obligations;
using WebApp.Pages.AdminPanel;
using WebApp.Resources;
using WebApp.Services.Obligations;

namespace ChemEats.Tests.WebApp.Pages.AdminPanel;

public class AdminObligationIdentifiersBaseTests
{
    private static readonly ObligationIdentifierDto Number = new(
        Guid.NewGuid(), "u1", "User One", Guid.NewGuid(), "Такса GSM",
        ObligationIdentifierKindDto.GsmNumber, "0888123456", null, DateTime.Now);

    [Fact]
    public async Task SaveFeeAsync_WhenAmountIsValid_ShouldCreateObligationForNumberAndCloseDialog()
    {
        Mock<IObligationDataService> obligationServiceMock = new();
        obligationServiceMock.Setup(service => service.CreateObligationAsync(It.Is<CreateOtherObligationDto>(dto =>
                dto.UserId == "u1"
                && dto.ObligationTypeId == Number.ObligationTypeId
                && dto.Amount == 23.45m
                && dto.Date == new DateTime(2026, 11, 15)
                && dto.IdentifierId == Number.Id)))
            .ReturnsAsync(CreateObligation(23.45m));
        obligationServiceMock.Setup(service => service.GetUserObligationsAsync("u1", null, null))
            .ReturnsAsync([CreateObligation(23.45m)]);

        TestHarness harness = new(obligationServiceMock.Object);
        harness.OpenFeeDialogPublic(Number);
        harness.SetFee(23.45m, new DateTime(2026, 11, 15));

        await harness.SaveFeeAsyncPublic();

        obligationServiceMock.VerifyAll();
        Assert.Null(harness.FeeIdentifierPublic);
        Assert.NotNull(harness.SuccessMessagePublic);
        Assert.Single(harness.SelectedObligationsPublic!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0d)]
    [InlineData(1.234)]
    public async Task SaveFeeAsync_WhenAmountIsInvalid_ShouldShowErrorAndNotCreate(double? amount)
    {
        Mock<IObligationDataService> obligationServiceMock = new();
        TestHarness harness = new(obligationServiceMock.Object);
        harness.OpenFeeDialogPublic(Number);
        harness.SetFee(amount.HasValue ? (decimal)amount.Value : null, DateTime.Today);

        await harness.SaveFeeAsyncPublic();

        Assert.NotNull(harness.FeeErrorPublic);
        Assert.NotNull(harness.FeeIdentifierPublic);
        obligationServiceMock.Verify(service => service.CreateObligationAsync(It.IsAny<CreateOtherObligationDto>()), Times.Never);
    }

    [Fact]
    public async Task SaveFeeAsync_WhenServerRejects_ShouldKeepDialogOpenWithError()
    {
        Mock<IObligationDataService> obligationServiceMock = new();
        obligationServiceMock.Setup(service => service.CreateObligationAsync(It.IsAny<CreateOtherObligationDto>()))
            .ReturnsAsync((OtherObligationDto?)null);
        TestHarness harness = new(obligationServiceMock.Object);
        harness.OpenFeeDialogPublic(Number);
        harness.SetFee(10m, DateTime.Today);

        await harness.SaveFeeAsyncPublic();

        Assert.NotNull(harness.FeeErrorPublic);
        Assert.NotNull(harness.FeeIdentifierPublic);
    }

    [Theory]
    [InlineData("0888123456", "0888 123 456")]
    [InlineData("021234567", "021234567")]
    public void FormatGsm_ShouldGroupTenDigitNumbers(string value, string expected)
    {
        Assert.Equal(expected, AdminObligationIdentifiersBase.FormatGsm(value));
    }

    private static OtherObligationDto CreateObligation(decimal amount) =>
        new(Guid.NewGuid(), "u1", "User One", Number.ObligationTypeId, "Такса GSM", amount, new DateTime(2026, 11, 15),
            DateTime.Now, "Admin", PaymentStatusDto.Unpaid, null, null, Number.Id, Number.Value);

    private sealed class TestHarness : AdminObligationIdentifiersBase
    {
        public TestHarness(IObligationDataService obligationDataService)
        {
            L = new PassThroughStringLocalizer<SharedResource>();
            ObligationDataService = obligationDataService;
        }

        public ObligationIdentifierDto? FeeIdentifierPublic => FeeIdentifier;
        public string? FeeErrorPublic => FeeError;
        public string? SuccessMessagePublic => SuccessMessage;
        public List<OtherObligationDto>? SelectedObligationsPublic => SelectedObligations;

        public void OpenFeeDialogPublic(ObligationIdentifierDto identifier) => OpenFeeDialog(identifier);

        public void SetFee(decimal? amount, DateTime? date)
        {
            FeeAmount = amount;
            FeeDate = date;
        }

        public Task SaveFeeAsyncPublic() => SaveFeeAsync();
    }
}
