using WebApp.Resources;
using ChemEats.Tests.TestInfrastructure;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.Common.Enums;
using Shared.DTOs.Obligations;
using WebApp.Pages.Orders;
using WebApp.Services.Obligations;

namespace ChemEats.Tests.WebApp.Pages.Orders;

public class MyObligationsPageTests : LocalizedTestContext
{
    private readonly Mock<IObligationDataService> _obligationDataServiceMock = new();

    public MyObligationsPageTests()
    {
        Services.AddSingleton(_obligationDataServiceMock.Object);
    }

    [Fact]
    public void MyObligations_WhenObligationsLoaded_ShouldRenderAllDatesWithUnpaidFirst()
    {
        _obligationDataServiceMock.Setup(service => service.GetMyObligationsAsync(null, null))
            .ReturnsAsync([
                CreateDto("Printer toner", 12.5m, PaymentStatusDto.Unpaid, DateTime.Today.AddMonths(-3)),
                CreateDto("Keyboard", 30m, PaymentStatusDto.Paid),
                CreateDto("Mouse", 7.5m, PaymentStatusDto.Unpaid)
            ]);

        IRenderedComponent<MyObligations> component = Render<MyObligations>();

        component.WaitForAssertion(() =>
        {
            IReadOnlyList<IElement> rows = component.FindAll("tbody tr");
            Assert.Equal(3, rows.Count);
            Assert.Contains("Mouse", rows[0].TextContent);
            Assert.Contains("Printer toner", rows[1].TextContent);
            Assert.Contains("Keyboard", rows[2].TextContent);
            Assert.Contains("Unpaid (2)", component.Find("tfoot").TextContent);
            Assert.Equal(20m.ToString("C"), component.Find(".my-obligations-unpaid-total").TextContent.Trim());
        });
        _obligationDataServiceMock.Verify(service => service.GetMyObligationsAsync(null, null), Times.Once);
    }

    [Fact]
    public void MyObligations_WhenNoObligations_ShouldShowEmptyMessage()
    {
        _obligationDataServiceMock.Setup(service => service.GetMyObligationsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync([]);

        IRenderedComponent<MyObligations> component = Render<MyObligations>();

        component.WaitForAssertion(() =>
        {
            Assert.Contains("No other obligations for this period.", component.Markup);
            Assert.Empty(component.FindAll("table"));
        });
    }

    [Fact]
    public void MyObligations_WhenServiceFails_ShouldShowError()
    {
        _obligationDataServiceMock.Setup(service => service.GetMyObligationsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync((List<OtherObligationDto>?)null);

        IRenderedComponent<MyObligations> component = Render<MyObligations>();

        component.WaitForAssertion(() =>
            Assert.Contains("Failed to load your obligations", component.Find(".alert-danger").TextContent));
    }

    private static OtherObligationDto CreateDto(string description, decimal amount, PaymentStatusDto status, DateTime? date = null) =>
        new(Guid.NewGuid(), "u1", "User One", Guid.NewGuid(), description, amount, date ?? DateTime.Today, DateTime.Now, "Admin",
            status, status == PaymentStatusDto.Paid ? DateTime.Today : null, null);
}
