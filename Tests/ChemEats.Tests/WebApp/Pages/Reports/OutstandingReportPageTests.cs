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
using WebApp.Pages.Reports;
using WebApp.Services.Obligations;
using WebApp.Services.Orders;

namespace ChemEats.Tests.WebApp.Pages.Reports;

public class OutstandingReportPageTests : LocalizedTestContext
{
    private static readonly DateTime StartDate = new(2026, 10, 1);
    private static readonly DateTime EndDate = new(2026, 10, 24);

    private readonly Mock<IOrderDataService> _orderDataServiceMock = new();
    private readonly Mock<IObligationTypeDataService> _obligationTypeDataServiceMock = new();

    public OutstandingReportPageTests()
    {
        Services.AddSingleton(_orderDataServiceMock.Object);
        Services.AddSingleton(_obligationTypeDataServiceMock.Object);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void OutstandingReport_WhenSummariesLoaded_ShouldRenderPeriodRowsAndGrandTotal()
    {
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync([
                new EmployeeOutstandingSummaryDto("u1", "Иван Петров", 3, 30m, 6m, 24m),
                new EmployeeOutstandingSummaryDto("u2", "Мария Иванова", 1, 9m, 3m, 6m)
            ]);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        Assert.Equal("01.10.2026 – 24.10.2026", component.Find(".report-period").TextContent.Trim());

        List<string> rows = component.FindAll("table.report-table tbody tr")
            .Select(row => string.Join("|", row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim())))
            .ToList();
        Assert.Equal(
        [
            $"1|Иван Петров|{24m:0.00 €}|{0m:0.00 €}|{24m:0.00 €}|",
            $"2|Мария Иванова|{6m:0.00 €}|{0m:0.00 €}|{6m:0.00 €}|"
        ], rows);

        IElement totalRow = component.Find("table.report-table tfoot tr");
        Assert.Contains("Grand Total", totalRow.TextContent);
        Assert.Contains(30m.ToString("0.00 €"), component.Find(".report-total-amount").TextContent);
    }

    [Fact]
    public void OutstandingReport_WhenEmployeeHasOtherObligations_ShouldShowColumnPerExpenseTypeAndSumEach()
    {
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync([
                new EmployeeOutstandingSummaryDto("u1", "Иван Петров", 2, 20m, 6m, 14m, 1, 4m, OtherUnpaidCount: 2, OtherAmount: 15.5m,
                    OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 1, 5.5m), new ExpenseTypeSummaryDto("Стари задължения", 1, 10m)]),
                new EmployeeOutstandingSummaryDto("u2", "Мария Иванова", 0, 0m, 0m, 0m, OtherUnpaidCount: 1, OtherAmount: 8m,
                    OtherByType: [new ExpenseTypeSummaryDto("Такса GSM", 1, 8m)])
            ]);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        List<string> rows = component.FindAll("table.report-table tbody tr")
            .Select(row => string.Join("|", row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim())))
            .ToList();
        Assert.Equal(
        [
            $"1|Иван Петров|{14m:0.00 €}|{4m:0.00 €}|{10m:0.00 €}|{5.5m:0.00 €}|{33.5m:0.00 €}|",
            $"2|Мария Иванова|{0m:0.00 €}|{0m:0.00 €}|{0m:0.00 €}|{8m:0.00 €}|{8m:0.00 €}|"
        ], rows);
        Assert.Equal(
            $"Grand Total|{14m:0.00 €}|{4m:0.00 €}|{10m:0.00 €}|{13.5m:0.00 €}|{41.5m:0.00 €}|",
            string.Join("|", component.FindAll("tfoot td").Select(cell => cell.TextContent.Trim())));
        Assert.DoesNotContain("Unpaid Orders", component.Find("thead").TextContent);
        Assert.Contains(41.5m.ToString("0.00 €"), component.Find(".report-total-amount").TextContent);
    }

    [Fact]
    public void OutstandingReport_WhenSummariesLoaded_ShouldRenderEmptySignatureCellForEveryEmployee()
    {
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync([
                new EmployeeOutstandingSummaryDto("u1", "Иван Петров", 3, 30m, 6m, 24m),
                new EmployeeOutstandingSummaryDto("u2", "Мария Иванова", 1, 9m, 3m, 6m)
            ]);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        Assert.Equal("Signature", component.Find("table.report-table thead th:last-child").TextContent.Trim());
        IReadOnlyList<IElement> signatureCells = component.FindAll("table.report-table tbody td.col-signature");
        Assert.Equal(2, signatureCells.Count);
        Assert.All(signatureCells, cell => Assert.Empty(cell.TextContent.Trim()));
    }

    [Fact]
    public void OutstandingReport_WhenNobodyOwesAnExpenseType_ShouldStillRenderItsColumnAndPrintInLandscape()
    {
        _obligationTypeDataServiceMock.Setup(service => service.GetObligationTypesAsync())
            .ReturnsAsync([
                new ObligationTypeDto(Guid.NewGuid(), "Такса GSM", ObligationIdentifierKindDto.None),
                new ObligationTypeDto(Guid.NewGuid(), "Паркинг", ObligationIdentifierKindDto.None)
            ]);
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Иван Петров", 3, 30m, 6m, 24m)]);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        string header = component.Find("table.report-table thead").TextContent;
        Assert.Contains("Паркинг", header);
        Assert.Contains("Такса GSM", header);
        Assert.Contains("@page { size: A4 landscape; }", component.Markup);
    }

    [Fact]
    public void OutstandingReport_WhenPeriodIsMissing_ShouldShowErrorAndNotCallService()
    {
        IRenderedComponent<OutstandingReport> component = Render<OutstandingReport>();

        Assert.Contains("The report period is missing", component.Find(".report-message").TextContent);
        _orderDataServiceMock.Verify(
            service => service.GetOutstandingSummaryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()),
            Times.Never);
    }

    [Fact]
    public void OutstandingReport_WhenServiceFails_ShouldShowError()
    {
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync((List<EmployeeOutstandingSummaryDto>?)null);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        Assert.Contains("could not be loaded", component.Find(".report-message").TextContent);
    }

    [Fact]
    public void PrintButton_WhenClicked_ShouldInvokeBrowserPrint()
    {
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync([]);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        component.Find("button.btn-primary").Click();

        JSInterop.VerifyInvoke("print");
    }

    [Fact]
    public void BackButton_WhenClicked_ShouldReturnToSummaryWithSamePeriod()
    {
        _orderDataServiceMock.Setup(service => service.GetOutstandingSummaryAsync(StartDate, EndDate))
            .ReturnsAsync([]);

        IRenderedComponent<OutstandingReport> component = RenderReport(StartDate, EndDate);

        component.Find("button.btn-outline-secondary").Click();

        NavigationManager navigationManager = Services.GetRequiredService<NavigationManager>();
        Assert.EndsWith("/admin/payments/summary?startDate=2026-10-01&endDate=2026-10-24", navigationManager.Uri);
    }

    [Fact]
    public void OutstandingReport_WhenAllDatesIsSet_ShouldLoadAllUnpaid()
    {
        _orderDataServiceMock.Setup(service => service.GetAllOutstandingAsync(null))
            .ReturnsAsync([new EmployeeOutstandingSummaryDto("u1", "Иван Петров", 2, 20m, 0m, 20m)]);

        Services.GetRequiredService<NavigationManager>().NavigateTo(OutstandingReportBase.AllDatesPageUrl);
        IRenderedComponent<OutstandingReport> component = Render<OutstandingReport>();

        Assert.Equal("All dates", component.Find(".report-period").TextContent.Trim());
        Assert.Contains(20m.ToString("0.00 €"), component.Find(".report-total-amount").TextContent);
    }

    private IRenderedComponent<OutstandingReport> RenderReport(DateTime startDate, DateTime endDate)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(OutstandingReportBase.PageUrl(startDate, endDate));
        return Render<OutstandingReport>();
    }
}
