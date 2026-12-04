using WebApp.Resources;
using ChemEats.Tests.TestInfrastructure;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shared.Common.Enums;
using Shared.DTOs.Obligations;
using Shared.DTOs.Orders;
using WebApp.Pages.AdminPanel;
using WebApp.Services.Obligations;
using WebApp.Services.Orders;

namespace ChemEats.Tests.WebApp.Pages.AdminPanel;

public class AdminPaymentsSummaryPageTests : LocalizedTestContext
{
    private readonly Mock<IObligationTypeDataService> _obligationTypeDataServiceMock = new();
    private readonly Mock<IObligationDataService> _obligationDataServiceMock = new();

    public AdminPaymentsSummaryPageTests()
    {
        Services.AddSingleton(_obligationTypeDataServiceMock.Object);
        Services.AddSingleton(_obligationDataServiceMock.Object);
    }

    [Fact]
    public void AdminPaymentsSummary_WhenNobodyOwesAnExpenseType_ShouldStillRenderItsColumn()
    {
        _obligationTypeDataServiceMock.Setup(service => service.GetObligationTypesAsync())
            .ReturnsAsync([
                new ObligationTypeDto(Guid.NewGuid(), "Такса GSM", ObligationIdentifierKindDto.None),
                new ObligationTypeDto(Guid.NewGuid(), "Паркинг", ObligationIdentifierKindDto.None)
            ]);
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([
                new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, OtherUnpaidCount: 1, OtherAmount: 5m,
                    OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 1, 5m)])
            ]);
        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
            Assert.Equal(["Паркинг", "Такса GSM"], component.FindAll("th.expense-type-column").Select(th => th.TextContent.Trim())));
    }

    [Fact]
    public void AdminPaymentsSummary_WhenSummariesLoaded_ShouldRenderEmployeeRowsAndGrandTotal()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([
                new EmployeeOutstandingSummaryDto("u1", "Alpha User", 3, 30m, 6m, 24m),
                new EmployeeOutstandingSummaryDto("u2", "Beta User", 1, 9m, 3m, 6m)
            ]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
        {
            IReadOnlyList<IElement> rows = component.FindAll("tbody tr");
            Assert.Equal(2, rows.Count);
            Assert.Contains("Alpha User", rows[0].TextContent);
            Assert.Contains("Beta User", rows[1].TextContent);

            IElement totalRow = component.Find("tfoot tr");
            Assert.Contains("Grand Total", totalRow.TextContent);
            Assert.Equal("4", totalRow.QuerySelectorAll("td")[1].TextContent.Trim());
        });
    }

    [Fact]
    public void AdminPaymentsSummary_WhenNoUnpaidOrders_ShouldRenderEmptyMessage()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
        {
            Assert.Contains("No unpaid orders up to the end of this period", component.Markup);
            Assert.Empty(component.FindAll("table"));
        });
    }

    [Fact]
    public void AdminPaymentsSummary_WhenPeriodIsInQuery_ShouldLoadThatPeriodAndShowIt()
    {
        DateTime startDate = new(2026, 9, 1);
        DateTime endDate = new(2026, 9, 30);

        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(startDate, endDate))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m)]);

        Services.AddSingleton(orderDataServiceMock.Object);

        Services.GetRequiredService<NavigationManager>().NavigateTo(AdminPaymentsSummaryBase.PageUrl(startDate, endDate));
        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
            Assert.Contains("Period: 01.09.2026 – 30.09.2026", component.Find(".outstanding-period").TextContent));
        orderDataServiceMock.Verify(service => service.GetOutstandingSummaryAsync(startDate, endDate), Times.Once);
    }

    [Fact]
    public void AdminPaymentsSummary_WhenEmployeeHasEarlierDebt_ShouldShowEarlierAndTotalDue()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, 2, 5m)]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
        {
            IElement row = component.Find("tbody tr");
            List<string> cells = row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).ToList();
            Assert.Contains("(2)", cells[3]);
            Assert.Contains("12", cells[4]);
        });
    }

    [Fact]
    public void AdminPaymentsSummary_WhenEmployeeHasOtherObligations_ShouldShowLinkAndIncludeThemInTotalDue()
    {
        DateTime startDate = new(2026, 9, 1);
        DateTime endDate = new(2026, 9, 30);

        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(startDate, endDate, null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, OtherUnpaidCount: 2, OtherAmount: 25m,
                OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 2, 25m)])]);

        Services.AddSingleton(orderDataServiceMock.Object);

        Services.GetRequiredService<NavigationManager>().NavigateTo(AdminPaymentsSummaryBase.PageUrl(startDate, endDate));
        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
        {
            IElement link = component.Find("a.other-obligations-link");
            Assert.Contains("(2)", link.TextContent);
            Assert.Equal("/admin/payments/obligations?userId=u1&endDate=2026-09-30", link.GetAttribute("href"));

            List<string> cells = component.Find("tbody tr").QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).ToList();
            Assert.Contains("32", cells[5]);
        });
    }

    [Fact]
    public void AdminPaymentsSummary_WhenSeveralExpenseTypes_ShouldRenderAndSumOneColumnPerType()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([
                new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, OtherUnpaidCount: 2, OtherAmount: 25m,
                    OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 1, 5m), new ExpenseTypeSummaryDto("Стари задължения", 1, 20m)]),
                new EmployeeOutstandingSummaryDto("u2", "Beta User", 0, 0m, 0m, 0m, OtherUnpaidCount: 1, OtherAmount: 6m,
                    OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 1, 6m)])
            ]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
        {
            Assert.Equal(["Стари задължения", "Такса GSM"], component.FindAll("th.expense-type-column").Select(th => th.TextContent.Trim()));

            List<string> betaCells = component.FindAll("tbody tr")[1].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).ToList();
            Assert.Equal("—", betaCells[4]);
            Assert.Contains("6", betaCells[5]);

            List<string> totals = component.Find("tfoot tr").QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).ToList();
            Assert.Contains("20", totals[4]);
            Assert.Contains("11", totals[5]);
            Assert.Contains("38", totals[6]);
        });
    }

    [Fact]
    public void AdminPaymentsSummary_WhenEmployeeOwesOnlyOtherObligations_ShouldPayOnlyThem()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 0, 0m, 0m, 0m, OtherUnpaidCount: 1, OtherAmount: 9m,
                OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 1, 9m)])]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
        {
            Assert.Single(component.FindAll("a.other-obligations-link"));
            Assert.Single(component.FindAll("button.pay-row-button"));
        });

        component.Find("button.pay-row-button").Click();
        component.Find("button.confirm-payment-button").Click();

        _obligationDataServiceMock.Verify(service => service.PayAllUnpaidAsync(It.Is<ObligationPayAllRequestDto>(r => r.UserId == "u1")), Times.Once);
        orderDataServiceMock.Verify(service => service.PayAllUnpaidAsync(It.IsAny<PayAllUnpaidRequestDto>()), Times.Never);
    }

    [Fact]
    public void PayButton_WhenConfirmed_ShouldPayFoodAndOtherObligationsUpToLoadedEndDateAndReload()
    {
        DateTime startDate = new(2026, 9, 1);
        DateTime endDate = new(2026, 9, 30);

        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(startDate, endDate, null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, 1, 4m, 2, 25m,
                [new ExpenseTypeSummaryDto("Такса GSM", 2, 25m)])]);
        orderDataServiceMock.Setup(service => service.PayAllUnpaidAsync(new PayAllUnpaidRequestDto("u1", endDate)))
            .ReturnsAsync(new OrderPayResponseDto(2, 11m));
        _obligationDataServiceMock.Setup(service => service.PayAllUnpaidAsync(new ObligationPayAllRequestDto("u1", endDate)))
            .ReturnsAsync(new ObligationPayResponseDto(2, 25m));

        Services.AddSingleton(orderDataServiceMock.Object);

        Services.GetRequiredService<NavigationManager>().NavigateTo(AdminPaymentsSummaryBase.PageUrl(startDate, endDate));
        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() => component.Find("button.pay-row-button").Click());

        Assert.Contains("36", component.Find(".payment-total").TextContent);
        Assert.Contains("Такса GSM", component.Find(".payment-dialog").TextContent);
        orderDataServiceMock.Verify(service => service.PayAllUnpaidAsync(It.IsAny<PayAllUnpaidRequestDto>()), Times.Never);

        component.Find("button.confirm-payment-button").Click();

        component.WaitForAssertion(() =>
        {
            string message = component.Find(".alert-success").TextContent;
            Assert.Contains("Alpha User: everything is marked as paid", message);
            Assert.Contains("36", message);
            Assert.Empty(component.FindAll(".payment-dialog"));
            _obligationDataServiceMock.Verify(service => service.PayAllUnpaidAsync(new ObligationPayAllRequestDto("u1", endDate)), Times.Once);
            orderDataServiceMock.Verify(service => service.PayAllUnpaidAsync(new PayAllUnpaidRequestDto("u1", endDate)), Times.Once);
            orderDataServiceMock.Verify(service => service.GetOutstandingSummaryAsync(startDate, endDate, null), Times.Exactly(2));
        });
    }

    [Fact]
    public void PayButton_WhenOtherObligationsFail_ShouldReportThatOnlyFoodWasPaidAndReload()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, OtherUnpaidCount: 1, OtherAmount: 25m)]);
        orderDataServiceMock.Setup(service => service.PayAllUnpaidAsync(It.IsAny<PayAllUnpaidRequestDto>()))
            .ReturnsAsync(new OrderPayResponseDto(1, 7m));
        _obligationDataServiceMock.Setup(service => service.PayAllUnpaidAsync(It.IsAny<ObligationPayAllRequestDto>()))
            .ThrowsAsync(new HttpRequestException("offline"));

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() => component.Find("button.pay-row-button").Click());
        component.Find("button.confirm-payment-button").Click();

        component.WaitForAssertion(() =>
            Assert.Contains("Only the food of Alpha User was paid", component.Find(".alert-danger").TextContent));
        Assert.Empty(component.FindAll(".alert-success"));
        orderDataServiceMock.Verify(
            service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null),
            Times.Exactly(2));
    }

    [Fact]
    public void PayButton_WhenFoodFails_ShouldNotPayOtherObligations()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m, OtherUnpaidCount: 1, OtherAmount: 25m)]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() => component.Find("button.pay-row-button").Click());
        component.Find("button.confirm-payment-button").Click();

        component.WaitForAssertion(() =>
            Assert.Contains("Failed to process the payment for Alpha User", component.Find(".alert-danger").TextContent));
        _obligationDataServiceMock.Verify(service => service.PayAllUnpaidAsync(It.IsAny<ObligationPayAllRequestDto>()), Times.Never);
    }

    [Fact]
    public void PayButton_WhenConfirmationIsDeclined_ShouldNotPay()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m)]);

        Services.AddSingleton(orderDataServiceMock.Object);

        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() => component.Find("button.pay-row-button").Click());
        component.Find("button.cancel-payment-button").Click();

        orderDataServiceMock.Verify(service => service.PayAllUnpaidAsync(It.IsAny<PayAllUnpaidRequestDto>()), Times.Never);
        Assert.Empty(component.FindAll(".alert-success"));
    }

    [Fact]
    public void AdminPaymentsSummary_WhenAllDatesIsInQuery_ShouldLoadAllUnpaidAndPayWithoutDate()
    {
        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetAllOutstandingAsync(null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 3, 30m, 0m, 30m)]);
        orderDataServiceMock.Setup(service => service.PayAllUnpaidAsync(new PayAllUnpaidRequestDto("u1", null)))
            .ReturnsAsync(new OrderPayResponseDto(3, 30m));

        Services.AddSingleton(orderDataServiceMock.Object);

        Services.GetRequiredService<NavigationManager>().NavigateTo(AdminPaymentsSummaryBase.AllDatesPageUrl);
        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() =>
            Assert.Contains("Period: All dates", component.Find(".outstanding-period").TextContent));

        component.Find("button.pay-row-button").Click();
        component.Find("button.confirm-payment-button").Click();

        component.WaitForAssertion(() =>
            orderDataServiceMock.Verify(service => service.PayAllUnpaidAsync(new PayAllUnpaidRequestDto("u1", null)), Times.Once));
        orderDataServiceMock.Verify(
            service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string?>()),
            Times.Never);
    }

    [Fact]
    public void PrintButton_WhenClicked_ShouldNavigateToPrintableReportForLoadedPeriod()
    {
        DateTime startDate = new(2026, 9, 1);
        DateTime endDate = new(2026, 9, 30);

        Mock<IOrderDataService> orderDataServiceMock = new();
        orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(startDate, endDate))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Alpha User", 1, 10m, 3m, 7m)]);

        Services.AddSingleton(orderDataServiceMock.Object);

        Services.GetRequiredService<NavigationManager>().NavigateTo(AdminPaymentsSummaryBase.PageUrl(startDate, endDate));
        IRenderedComponent<AdminPaymentsSummary> component = Render<AdminPaymentsSummary>();

        component.WaitForAssertion(() => component.Find("button.btn-outline-primary").Click());

        NavigationManager navigationManager = Services.GetRequiredService<NavigationManager>();
        Assert.EndsWith("/reports/outstanding?startDate=2026-09-01&endDate=2026-09-30", navigationManager.Uri);
    }
}
