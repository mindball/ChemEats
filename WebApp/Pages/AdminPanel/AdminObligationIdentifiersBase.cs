using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Shared.Common.Enums;
using Shared.DTOs.Employees;
using Shared.DTOs.Obligations;
using WebApp.Infrastructure.Localization;
using WebApp.Services.Employees;
using WebApp.Services.Obligations;

namespace WebApp.Pages.AdminPanel;

// Employee identifiers per expense type (e.g. GSM numbers): list, search, add, remove, and the
// obligations of the employee a number belongs to.
public class AdminObligationIdentifiersBase : LocalizedComponentBase
{
    public const string BasePageUrl = "/admin/payments/identifiers";
    public const int LabelMaxLength = 100;

    [Inject] protected IObligationIdentifierDataService IdentifierDataService { get; init; } = null!;
    [Inject] protected IObligationTypeDataService ObligationTypeDataService { get; init; } = null!;
    [Inject] protected IObligationDataService ObligationDataService { get; init; } = null!;
    [Inject] protected IEmployeeDataService EmployeeDataService { get; init; } = null!;
    [Inject] protected IJSRuntime JsRuntime { get; init; } = null!;

    protected List<EmployeeDto> Employees { get; private set; } = [];

    // Only types that keep employee identifiers.
    protected List<ObligationTypeDto> IdentifierTypes { get; private set; } = [];
    protected List<ObligationIdentifierDto>? Identifiers { get; private set; }

    protected string? SearchText { get; set; }
    protected Guid? FilterTypeId { get; set; }
    protected string FilterTypeValue
    {
        get => FilterTypeId?.ToString() ?? string.Empty;
        set => FilterTypeId = Guid.TryParse(value, out Guid id) ? id : null;
    }

    protected string? FormUserId { get; set; }
    protected Guid? FormTypeId { get; set; }
    protected string FormTypeValue
    {
        get => FormTypeId?.ToString() ?? string.Empty;
        set => FormTypeId = Guid.TryParse(value, out Guid id) ? id : null;
    }
    protected string? FormValue { get; set; }
    protected string? FormLabel { get; set; }

    // The identifier whose employee's obligations are shown below the list.
    protected ObligationIdentifierDto? SelectedIdentifier { get; private set; }
    protected List<OtherObligationDto>? SelectedObligations { get; private set; }

    // Quick "add fee" dialog for one number, so an invoice can be entered without leaving the page.
    protected ObligationIdentifierDto? FeeIdentifier { get; private set; }
    protected decimal? FeeAmount { get; set; }
    protected DateTime? FeeDate { get; set; }
    protected string? FeeError { get; private set; }

    protected bool IsLoading { get; private set; }
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; set; }
    protected string? SuccessMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        IsLoading = true;

        try
        {
            List<EmployeeDto> employees = await EmployeeDataService.GetAllEmployeesAsync();
            Employees = employees.OrderBy(e => e.FullName).ToList();

            List<ObligationTypeDto>? types = await ObligationTypeDataService.GetObligationTypesAsync();
            if (types is null)
                ErrorMessage = L["Failed to load the expense types."];

            IdentifierTypes = (types ?? [])
                .Where(t => t.IdentifierKind != ObligationIdentifierKindDto.None)
                .ToList();

            if (IdentifierTypes.Count == 1)
                FormTypeId = IdentifierTypes[0].Id;
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to load employees: {0}", ex.Message];
        }
        finally
        {
            IsLoading = false;
        }

        await LoadIdentifiersAsync();
    }

    protected async Task LoadIdentifiersAsync()
    {
        IsLoading = true;

        try
        {
            Identifiers = await IdentifierDataService.GetIdentifiersAsync(FilterTypeId, null, SearchText);

            if (Identifiers is null)
            {
                ErrorMessage = L["Failed to load the numbers. Please try again."];
                return;
            }

            // A single match is the usual case when searching by a number from the invoice.
            if (Identifiers.Count == 1 && !string.IsNullOrWhiteSpace(SearchText))
                await SelectAsync(Identifiers[0]);
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to load the numbers: {0}", ex.Message];
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task ClearSearchAsync()
    {
        SearchText = null;
        FilterTypeId = null;
        SelectedIdentifier = null;
        SelectedObligations = null;
        await LoadIdentifiersAsync();
    }

    protected async Task SelectAsync(ObligationIdentifierDto identifier)
    {
        SelectedIdentifier = identifier;
        SelectedObligations = null;

        try
        {
            List<OtherObligationDto>? obligations = await ObligationDataService.GetUserObligationsAsync(identifier.UserId);
            if (obligations is null)
            {
                ErrorMessage = L["Failed to load the obligations. Please try again."];
                return;
            }

            SelectedObligations = obligations
                .Where(o => o.ObligationTypeId == identifier.ObligationTypeId)
                .OrderByDescending(o => o.Date)
                .ToList();
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to load the obligations: {0}", ex.Message];
        }
    }

    protected string? ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(FormUserId))
            return L["Please select an employee."];

        if (!FormTypeId.HasValue || IdentifierTypes.All(t => t.Id != FormTypeId.Value))
            return L["Please select an expense type."];

        if (string.IsNullOrWhiteSpace(FormValue))
            return L["Please enter a number."];

        if (FormLabel is not null && FormLabel.Trim().Length > LabelMaxLength)
            return L["Note cannot be longer than {0} characters.", LabelMaxLength];

        return null;
    }

    protected async Task AddAsync()
    {
        if (IsProcessing)
            return;

        string? validationError = ValidateForm();
        if (validationError is not null)
        {
            ErrorMessage = validationError;
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            (ObligationIdentifierDto? created, string? error) = await IdentifierDataService.CreateIdentifierAsync(
                new CreateObligationIdentifierDto(FormUserId!, FormTypeId!.Value, FormValue!.Trim(), FormLabel?.Trim()));

            if (created is null)
            {
                ErrorMessage = L["Failed to add the number: {0}", error ?? L["Please try again."].Value];
                return;
            }

            SuccessMessage = L["Number {0} added for {1}.", FormatValue(created), created.EmployeeName];
            FormValue = null;
            FormLabel = null;
            await LoadIdentifiersAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to add the number: {0}", ex.Message];
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected async Task DeleteAsync(ObligationIdentifierDto identifier)
    {
        if (IsProcessing)
            return;

        bool confirmed = await JsRuntime.InvokeAsync<bool>(
            "confirm",
            L["Remove number {0} of {1}? Existing obligations keep the number.", FormatValue(identifier), identifier.EmployeeName].Value);

        if (!confirmed)
            return;

        IsProcessing = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            bool deleted = await IdentifierDataService.DeleteIdentifierAsync(identifier.Id);
            if (!deleted)
            {
                ErrorMessage = L["Failed to remove the number. Please try again."];
                return;
            }

            SuccessMessage = L["Number {0} removed.", FormatValue(identifier)];
            if (SelectedIdentifier?.Id == identifier.Id)
            {
                SelectedIdentifier = null;
                SelectedObligations = null;
            }

            await LoadIdentifiersAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = L["Failed to remove the number: {0}", ex.Message];
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected void OpenFeeDialog(ObligationIdentifierDto identifier)
    {
        FeeIdentifier = identifier;
        FeeAmount = null;
        FeeDate = DateTime.Today;
        FeeError = null;
    }

    protected void CloseFeeDialog()
    {
        FeeIdentifier = null;
        FeeError = null;
    }

    protected string? ValidateFee()
    {
        if (!FeeAmount.HasValue || FeeAmount.Value <= 0m)
            return L["Amount must be greater than zero."];

        if (decimal.Round(FeeAmount.Value, 2) != FeeAmount.Value)
            return L["Amount cannot have more than two decimal places."];

        if (!FeeDate.HasValue)
            return L["Date is required."];

        return null;
    }

    protected async Task SaveFeeAsync()
    {
        if (FeeIdentifier is null || IsProcessing)
            return;

        FeeError = ValidateFee();
        if (FeeError is not null)
            return;

        IsProcessing = true;
        ErrorMessage = null;
        SuccessMessage = null;

        try
        {
            ObligationIdentifierDto identifier = FeeIdentifier;
            OtherObligationDto? created = await ObligationDataService.CreateObligationAsync(new CreateOtherObligationDto(
                identifier.UserId,
                identifier.ObligationTypeId,
                FeeAmount!.Value,
                FeeDate!.Value.Date,
                identifier.Id));

            if (created is null)
            {
                FeeError = L["Failed to save the obligation. Please try again."];
                return;
            }

            SuccessMessage = L["{0} ({1}) added for {2}, number {3}.",
                created.Description, AdminObligationsBase.FormatEuro(created.Amount), identifier.EmployeeName, FormatValue(identifier)];
            CloseFeeDialog();
            await SelectAsync(identifier);
        }
        catch (Exception ex)
        {
            FeeError = L["Failed to save the obligation: {0}", ex.Message];
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected static string FormatValue(ObligationIdentifierDto identifier) =>
        identifier.IdentifierKind == ObligationIdentifierKindDto.GsmNumber
            ? FormatGsm(identifier.Value)
            : identifier.Value;

    // 0888123456 -> 0888 123 456; other lengths are shown as stored.
    public static string FormatGsm(string value) =>
        value.Length == 10 ? $"{value[..4]} {value[4..7]} {value[7..]}" : value;
}
