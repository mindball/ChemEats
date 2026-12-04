using System.Globalization;
using Microsoft.AspNetCore.Components;
using Shared.DTOs.Obligations;
using Shared.DTOs.Orders;
using WebApp.Pages.Reports;
using WebApp.Services.Obligations;
using WebApp.Services.Orders;
using WebApp.Infrastructure.Localization;

namespace WebApp.Pages.AdminPanel;

public class AdminPaymentsSummaryBase : LocalizedComponentBase
{
    public const string BasePageUrl = "/admin/payments/summary";

    public const string AllDatesPageUrl = BasePageUrl + "?allDates=true";

    public static string PageUrl(DateTime startDate, DateTime endDate) =>
        $"{BasePageUrl}?startDate={startDate:yyyy-MM-dd}&endDate={endDate:yyyy-MM-dd}";

    [Inject] protected IOrderDataService OrderDataService { get; init; } = null!;
    [Inject] protected IObligationDataService ObligationDataService { get; init; } = null!;
    [Inject] protected IObligationTypeDataService ObligationTypeDataService { get; init; } = null!;
    [Inject] protected NavigationManager NavigationManager { get; init; } = null!;

    [SupplyParameterFromQuery(Name = "startDate")] public DateTime? QueryStartDate { get; set; }
    [SupplyParameterFromQuery(Name = "endDate")] public DateTime? QueryEndDate { get; set; }
    [SupplyParameterFromQuery(Name = "allDates")] public bool? QueryAllDates { get; set; }

    protected DateTime? StartDate { get; set; }
    protected DateTime? EndDate { get; set; }

    // Ignore the date filter and list every unpaid order.
    protected bool AllDates { get; set; }

    // The period the current results belong to; the date pickers may have been changed since.
    protected DateTime? LoadedStartDate { get; private set; }
    protected DateTime? LoadedEndDate { get; private set; }
    protected bool LoadedAllDates { get; private set; }

    protected string LoadedPeriodText =>
        LoadedAllDates
            ? L["All dates"]
            : LoadedStartDate.HasValue && LoadedEndDate.HasValue
                ? $"{LoadedStartDate.Value:dd.MM.yyyy} – {LoadedEndDate.Value:dd.MM.yyyy}"
                : string.Empty;

    protected List<EmployeeOutstandingSummaryDto>? Summaries { get; private set; }
    protected List<ObligationTypeDto>? ExpenseTypes { get; private set; }

    protected bool IsLoading { get; private set; }
    protected string? ErrorMessage { get; set; }
    protected string? SuccessMessage { get; set; }

    // The employee whose payment is in progress; all Pay buttons are disabled meanwhile.
    protected string? PayingUserId { get; private set; }

    // The employee whose payment is waiting for confirmation in the dialog.
    protected EmployeeOutstandingSummaryDto? PaymentToConfirm { get; private set; }

    protected int TotalUnpaidCount => Summaries?.Sum(s => s.UnpaidCount) ?? 0;
    protected decimal TotalGrossAmount => Summaries?.Sum(s => s.GrossAmount) ?? 0m;
    protected decimal TotalPortionAmount => Summaries?.Sum(s => s.PortionAmount) ?? 0m;
    protected decimal TotalNetAmount => Summaries?.Sum(s => s.NetAmount) ?? 0m;
    protected decimal TotalEarlierNetAmount => Summaries?.Sum(s => s.EarlierNetAmount) ?? 0m;
    protected int TotalOtherCount => Summaries?.Sum(s => s.OtherUnpaidCount) ?? 0;
    protected decimal TotalOtherAmount => Summaries?.Sum(s => s.OtherAmount) ?? 0m;
    protected IReadOnlyList<string?> ExpenseTypeNames => ExpenseTypeColumns.GetTypeNames(Summaries, ExpenseTypes);
    protected decimal GrandTotalDue => TotalNetAmount + TotalEarlierNetAmount + TotalOtherAmount;

    protected static bool HasUnpaidMeals(EmployeeOutstandingSummaryDto summary) =>
        summary.UnpaidCount + summary.EarlierUnpaidCount > 0;

    protected static decimal TotalDue(EmployeeOutstandingSummaryDto summary) =>
        summary.NetAmount + summary.EarlierNetAmount + summary.OtherAmount;

    // The summary counts other obligations up to the period end with no lower bound, so the link does the same.
    protected string OtherObligationsUrl(EmployeeOutstandingSummaryDto summary) =>
        AdminObligationsBase.EmployeeUnpaidPageUrl(summary.UserId, LoadedAllDates ? null : LoadedEndDate);

    protected override async Task OnInitializedAsync()
    {
        // Default: current month
        DateTime monthStart = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        StartDate = QueryStartDate ?? monthStart;
        EndDate = QueryEndDate ?? monthStart.AddMonths(1).AddDays(-1);
        AllDates = QueryAllDates == true;

        await LoadSummaryAsync();
    }

    protected async Task LoadSummaryAsync()
    {
        if (!AllDates)
        {
            if (!StartDate.HasValue || !EndDate.HasValue)
            {
                ErrorMessage = L["Please select a start and end date."];
                return;
            }

            if (EndDate.Value.Date < StartDate.Value.Date)
            {
                ErrorMessage = L["End date cannot be before start date."];
                return;
            }
        }

        IsLoading = true;
        ErrorMessage = null;
        Summaries = null;
        LoadedStartDate = null;
        LoadedEndDate = null;
        LoadedAllDates = false;

        try
        {
            List<EmployeeOutstandingSummaryDto>? summaries = AllDates
                ? await OrderDataService.GetAllOutstandingAsync()
                : await OrderDataService.GetOutstandingSummaryAsync(StartDate!.Value, EndDate!.Value);

            if (summaries is null)
            {
                ErrorMessage = L["Failed to load the outstanding summary. Please try again."];
                return;
            }

            ExpenseTypes = await ObligationTypeDataService.GetObligationTypesAsync();
            Summaries = summaries;

            if (AllDates)
            {
                LoadedAllDates = true;
            }
            else
            {
                LoadedStartDate = StartDate!.Value.Date;
                LoadedEndDate = EndDate!.Value.Date;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to load the outstanding summary: {0}", ex.Message];
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected void OpenPaymentDialog(EmployeeOutstandingSummaryDto summary)
    {
        if (PayingUserId is null)
            PaymentToConfirm = summary;
    }

    protected void ClosePaymentDialog() => PaymentToConfirm = null;

    protected async Task ConfirmPaymentAsync()
    {
        if (PaymentToConfirm is not { } summary || PayingUserId is not null || (!LoadedAllDates && !LoadedEndDate.HasValue))
            return;

        PaymentToConfirm = null;
        PayingUserId = summary.UserId;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            await PayEverythingAsync(summary, LoadedAllDates ? null : LoadedEndDate);
        }
        finally
        {
            PayingUserId = null;
        }
    }

    // Food and other obligations are two separate requests, so the second can fail after the first has been paid.
    private async Task PayEverythingAsync(EmployeeOutstandingSummaryDto summary, DateTime? upToDate)
    {
        decimal foodPaid = 0m;
        decimal otherPaid = 0m;
        bool isFoodPaid = false;
        string? error = null;

        try
        {
            if (HasUnpaidMeals(summary))
            {
                OrderPayResponseDto? result = await OrderDataService.PayAllUnpaidAsync(new PayAllUnpaidRequestDto(summary.UserId, upToDate));
                isFoodPaid = result is not null;
                foodPaid = result?.TotalPaid ?? 0m;

                if (result is null)
                    error = L["Failed to process the payment for {0}. Please try again.", summary.EmployeeName];
            }

            if (error is null && summary.OtherUnpaidCount > 0)
            {
                ObligationPayResponseDto? result = await ObligationDataService.PayAllUnpaidAsync(new ObligationPayAllRequestDto(summary.UserId, upToDate));
                otherPaid = result?.TotalPaid ?? 0m;

                if (result is null)
                    error = L["Failed to process the payment for {0}. Please try again.", summary.EmployeeName];
            }
        }
        catch (Exception ex)
        {
            error = L["Payment processing failed: {0}", ex.Message];
        }

        if (error is not null && !isFoodPaid)
        {
            ErrorMessage = error;
            return;
        }

        // Reload what was paid, even if the filters were changed in the meantime.
        AllDates = LoadedAllDates;
        if (!LoadedAllDates)
        {
            StartDate = LoadedStartDate;
            EndDate = LoadedEndDate;
        }

        await LoadSummaryAsync();

        if (error is null)
            SuccessMessage = L["{0}: everything is marked as paid. Total: {1}", summary.EmployeeName, FormatEuro(foodPaid + otherPaid)];
        else
            ErrorMessage = L["Only the food of {0} was paid ({1}). Paying the other expenses failed, please try again.", summary.EmployeeName, FormatEuro(foodPaid)];
    }

    protected void OpenPrintReport()
    {
        if (LoadedAllDates)
        {
            NavigationManager.NavigateTo(OutstandingReportBase.AllDatesPageUrl);
            return;
        }

        if (!LoadedStartDate.HasValue || !LoadedEndDate.HasValue)
            return;

        NavigationManager.NavigateTo(OutstandingReportBase.PageUrl(LoadedStartDate.Value, LoadedEndDate.Value));
    }

    protected static string FormatEuro(decimal amount)
    {
        NumberFormatInfo numberFormat = (NumberFormatInfo)CultureInfo.CurrentCulture.NumberFormat.Clone();

        if (ShouldForceEuroForBulgarianLev())
            numberFormat.CurrencySymbol = "€";

        return amount.ToString("C", numberFormat);
    }

    private static bool ShouldForceEuroForBulgarianLev()
    {
        string currencySymbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
        bool usesLevSymbol = currencySymbol.Contains("лв", StringComparison.OrdinalIgnoreCase);
        bool usesLevIsoCode = string.Equals(
            RegionInfo.CurrentRegion.ISOCurrencySymbol,
            "BGN",
            StringComparison.OrdinalIgnoreCase);

        return usesLevSymbol || usesLevIsoCode;
    }
}
