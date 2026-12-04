using Microsoft.AspNetCore.Components;
using Shared.Common.Enums;
using Shared.DTOs.Obligations;
using WebApp.Services.Obligations;
using WebApp.Infrastructure.Localization;

namespace WebApp.Pages.Orders;

public class MyObligationsBase : LocalizedComponentBase
{
    [Inject] protected IObligationDataService ObligationDataService { get; init; } = null!;

    protected DateTime? StartDate { get; set; }
    protected DateTime? EndDate { get; set; }

    protected List<OtherObligationDto>? Obligations { get; private set; }
    protected bool IsLoading { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected static bool IsUnpaid(OtherObligationDto obligation) =>
        obligation.PaymentStatus == PaymentStatusDto.Unpaid;

    protected int UnpaidCount => Obligations?.Count(IsUnpaid) ?? 0;
    protected decimal UnpaidTotal => Obligations?.Where(IsUnpaid).Sum(o => o.Amount) ?? 0m;
    protected decimal PaidTotal => Obligations?.Where(o => !IsUnpaid(o)).Sum(o => o.Amount) ?? 0m;

    protected override async Task OnInitializedAsync()
    {
        // No default period: a new obligation must show up whatever date the admin gave it
        await LoadObligationsAsync();
    }

    protected async Task LoadObligationsAsync()
    {
        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value.Date < StartDate.Value.Date)
        {
            ErrorMessage = L["End date cannot be before start date."];
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        Obligations = null;

        try
        {
            List<OtherObligationDto>? obligations = await ObligationDataService.GetMyObligationsAsync(StartDate, EndDate);

            Obligations = obligations?
                .OrderByDescending(IsUnpaid)
                .ThenByDescending(o => o.Date)
                .ToList();

            if (Obligations is null)
                ErrorMessage = L["Failed to load your obligations. Please try again."];
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to load your obligations: {0}", ex.Message];
        }
        finally
        {
            IsLoading = false;
        }
    }
}
