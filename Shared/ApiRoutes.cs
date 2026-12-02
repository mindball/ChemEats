namespace Shared;

public static class ApiRoutes
{
    public static class Menus
    {
        public const string Base = "api/menus";
        public const string Active = "active";
        public const string BySupplier = "supplier";
        public const string Date = "date";
        public const string ActiveUntil = "active-until";
        public const string ParseFile = "parse-file";

        // Route templates (used by WebApi endpoint mapping)
        public const string ByIdRoute = "{menuId:guid}";
        public const string BySupplierRoute = BySupplier + "/{supplierId:guid}";
        public const string UpdateDateRoute = "{menuId:guid}/" + Date;
        public const string UpdateActiveUntilRoute = "{menuId:guid}/" + ActiveUntil;

        // URL builders (used by WebApp HTTP client)
        public static string ById(Guid menuId) => $"{Base}/{menuId}";
        public static string BySupplierId(Guid supplierId) => $"{Base}/{BySupplier}/{supplierId}";
        public static string UpdateDate(Guid menuId) => $"{Base}/{menuId}/{Date}";
        public static string UpdateActiveUntil(Guid menuId) => $"{Base}/{menuId}/{ActiveUntil}";
        public static string Delete(Guid menuId) => $"{Base}/{menuId}";
    }

    public static class AdminMenus
    {
        public const string Base = "api/admin/menus";

        // Route templates (used by WebApi endpoint mapping)
        public const string FinalizeRoute = "{menuId:guid}/finalize";

        // URL builders (used by WebApp HTTP client)
        public static string Finalize(Guid menuId) => $"{Base}/{menuId}/finalize";
    }

    public static class Orders
    {
        public const string Base = "api/mealorders";
        public const string Me = "me";
        public const string MeItems = "me/items";
        public const string MePayments = "me/payments";
        public const string MePaymentsSummary = "me/payments/summary";

        // Route templates (used by WebApi endpoint mapping)
        public const string ByIdRoute = "{orderId:guid}";
        public const string MarkAsPaidRoute = "{orderId:guid}/pay";
        public const string MeByMenuRoute = "me/menu/{menuId:guid}";

        // URL builders (used by WebApp HTTP client)
        public static string ById(Guid orderId) => $"{Base}/{orderId}";
        public static string Delete(Guid orderId) => $"{Base}/{orderId}";
        public static string MarkAsPaid(Guid orderId) => $"{Base}/{orderId}/pay";
        public static string MeByMenu(Guid menuId) => $"{Base}/{Me}/menu/{menuId}";
    }

    public static class AdminOrders
    {
        public const string Base = "api/admin/mealorders";
        public const string OrderPay = "order-pay";
        public const string PayAll = "pay-all";
        public const string Outstanding = "outstanding";

        // Route templates (used by WebApi endpoint mapping)
        public const string UnpaidRoute = "unpaid/{userId}";
        public const string PeriodRoute = "period/{userId}";

        // URL builders (used by WebApp HTTP client)
        public static string Unpaid(string userId) => $"{Base}/unpaid/{Uri.EscapeDataString(userId)}";
        public static string Period(string userId) => $"{Base}/period/{Uri.EscapeDataString(userId)}";
        public static string PayAllUnpaid() => $"{Base}/{PayAll}";
        public static string OutstandingForPeriod(DateTime startDate, DateTime endDate, string? userId = null) =>
            $"{Base}/{Outstanding}?startDate={startDate:yyyy-MM-dd}&endDate={endDate:yyyy-MM-dd}"
            + (string.IsNullOrWhiteSpace(userId) ? string.Empty : $"&userId={Uri.EscapeDataString(userId)}");
        public static string OutstandingAllDates(string? userId = null) =>
            $"{Base}/{Outstanding}?allDates=true"
            + (string.IsNullOrWhiteSpace(userId) ? string.Empty : $"&userId={Uri.EscapeDataString(userId)}");
    }

    public static class Obligations
    {
        public const string Base = "api/obligations";
        public const string Me = "me";

        // URL builders (used by WebApp HTTP client)
        public static string MyObligations(DateTime? startDate = null, DateTime? endDate = null) =>
            $"{Base}/{Me}" + DateRangeQuery(startDate, endDate);
    }

    public static class AdminObligations
    {
        public const string Base = "api/admin/obligations";
        public const string Pay = "pay";
        public const string PayAll = "pay-all";

        // Route templates (used by WebApi endpoint mapping)
        public const string ByIdRoute = "{obligationId:guid}";
        public const string ByUserRoute = "user/{userId}";

        // URL builders (used by WebApp HTTP client)
        public static string ById(Guid obligationId) => $"{Base}/{obligationId}";
        public static string ByUser(string userId, DateTime? startDate = null, DateTime? endDate = null) =>
            $"{Base}/user/{Uri.EscapeDataString(userId)}" + DateRangeQuery(startDate, endDate);
        public static string PayObligations() => $"{Base}/{Pay}";
        public static string PayAllUnpaid() => $"{Base}/{PayAll}";
    }

    public static class AdminObligationTypes
    {
        public const string Base = "api/admin/obligation-types";

        // Route templates (used by WebApi endpoint mapping)
        public const string ByIdRoute = "{obligationTypeId:guid}";

        // URL builders (used by WebApp HTTP client)
        public static string ById(Guid obligationTypeId) => $"{Base}/{obligationTypeId}";
    }

    public static class AdminObligationIdentifiers
    {
        public const string Base = "api/admin/obligation-identifiers";

        // Route templates (used by WebApi endpoint mapping)
        public const string ByIdRoute = "{identifierId:guid}";

        // URL builders (used by WebApp HTTP client)
        public static string ById(Guid identifierId) => $"{Base}/{identifierId}";

        public static string List(Guid? obligationTypeId = null, string? userId = null, string? search = null)
        {
            List<string> query = [];
            if (obligationTypeId.HasValue) query.Add($"obligationTypeId={obligationTypeId.Value}");
            if (!string.IsNullOrWhiteSpace(userId)) query.Add($"userId={Uri.EscapeDataString(userId)}");
            if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search.Trim())}");
            return query.Count > 0 ? $"{Base}?{string.Join("&", query)}" : Base;
        }
    }

    private static string DateRangeQuery(DateTime? startDate, DateTime? endDate)
    {
        List<string> query = [];
        if (startDate.HasValue) query.Add($"startDate={startDate.Value:yyyy-MM-dd}");
        if (endDate.HasValue) query.Add($"endDate={endDate.Value:yyyy-MM-dd}");
        return query.Count > 0 ? "?" + string.Join("&", query) : string.Empty;
    }

    public static class Suppliers
    {
        public const string Base = "api/suppliers";

        // Route templates (used by WebApi endpoint mapping)
        public const string ByIdRoute = "{id:guid}";

        // URL builders (used by WebApp HTTP client)
        public static string ById(Guid id) => $"{Base}/{id}";
    }

    public static class Settings
    {
        public const string Base = "api/settings";
        public const string Portion = "portion";
    }

    public static class Employees
    {
        public const string Base = "api/employees";
        public const string Login = "api/login";
        public const string MyPassword = "me/password";

        // Route templates (used by WebApi endpoint mapping)
        public const string RolesRoute = "{userId}/roles/{roleName}";
        public const string ResetPasswordRoute = "{userId}/password/reset";

        // URL builders (used by WebApp HTTP client)
        public static string Create() => Base;

        public static string RoleAction(string userId, string roleName) =>
            $"{Base}/{Uri.EscapeDataString(userId)}/roles/{Uri.EscapeDataString(roleName)}";

        public static string ChangeMyPassword() =>
            $"{Base}/{MyPassword}";

        public static string ResetPassword(string userId) =>
            $"{Base}/{Uri.EscapeDataString(userId)}/password/reset";
    }

    public static class Notifications
    {
        public const string Base = "api/notifications";
        public const string Me = "me";

        // URL builders (used by WebApp HTTP client)
        public static string MySettings() => $"{Base}/{Me}";
    }

    public static class Reports
    {
        public const string Base = "api/reports";

        // Route templates (used by WebApi endpoint mapping)
        public const string MenuReportDataRoute = "menu/{menuId:guid}/data";

        // URL builders (used by WebApp HTTP client)
        public static string MenuReportData(Guid menuId) => $"{Base}/menu/{menuId}/data";
    }

    public static class Robots
    {
        public const string Base = "robots.txt";
    }
}
