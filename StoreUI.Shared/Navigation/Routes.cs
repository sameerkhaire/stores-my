namespace StoreUI.Pages.Navigation;

/// <summary>
/// Contains route definitions for the application.
/// </summary>
public static class Routes
{
    public static string GetRouteWithParam(string path, string key, string value) => $"{path}?{key}={value}";

    /// <summary>
    /// Contains authentication-related route constants.
    /// </summary>
    public static class Auth
    {
        public const string Login = "/login";
        public const string LoginSSO = "/auth/sso";
        public const string AutoSSOLogin = "/ssoLogin"; //<- Do not change this, as it is also configured at Tim's end.
        public const string ForgotPassword = "/auth/forgot-password";
        public const string ResetPassword = "/auth/reset-password";
        public const string ResetPasswordConfirmation = "/auth/reset-password/confirmed";
        public const string ChangePassword = "/auth/change-password";
        public const string ChangePasswordConfirmation = "/auth/change-password/confirmed";
        public const string Choose2FAMethod = "/auth/2FA/choose-method";
        public const string TwoFactorVerificationCode = "/auth/2FA/verification-code";
        public const string DomainNotFound = "/notfound";
    }

    /// <summary>
    /// Contains settings route constants.
    /// </summary>
    public static class Settings
    {
        public const string Events = "/events";
    }

    /// <summary>
    /// Contains transaction-related route constants.
    /// </summary>
    public static class Transaction
    {
        public const string Transactions = "/transactions";
        public const string TransactionDetails = "/transactions/detail/{transactionId}";
    }

    /// <summary>
    /// Contains drawer-related route constants.
    /// </summary>
    public static class Drawers
    {
        public const string ManageDrawers = "/manage-drawers";
        public const string OpenDrawer = "/drawer/open";
        public const string OpenNewDrawer = "/drawer/open/new";
        public const string OpenOtherDayDrawer = "/drawer/open/other-day";
        public const string CloseDrawer = "/drawer/close";
        public const string CloseDrawerById = "/drawer/close/{drawerId}";
    }
    
    /// <summary>
    /// Contains button layout-related route constants.
    /// </summary>
    public static class ButtonLayouts
    {
        public const string LayoutList = "/buttons";
        public const string AddLayout = "/buttons/layout";
        public const string BulkConfiguration = "/bulk-config";
    }
    
    /// <summary>
    /// Contains terminal-related route constants.
    /// </summary>
    public static class Terminal
    {
        public const string Terminals = "/terminals";
        public const string AddTerminals = "/terminals/add";
        public const string EditTerminals = "/terminals/edit/{terminalId}";
    }

    public static class Item
    {
        public const string Items = "/items";
    }

    public static class SalesTax
    {
        public const string SalesTaxList = "/settings/sales-tax";
        public const string AddSalesTaxZone = "/settings/sales-tax/add";
        public const string EditSalesTaxZone = "/settings/sales-tax/{salesTaxZoneId}";
    }

    public static class UserRole
    {
        public const string UserRoleListing = "/roles";
        public const string AddEditUserRole = "/roles/addEditRole";
    }

    public static class ImageLibrary
    {
        public const string ImageLibraryPage = "/settings/image-library";
       
    }

    /// <summary>
    /// Contains navigation menu route constants used in StoreAppBar.razor.
    /// </summary>
    public static class NavRoutes
    {
        public const string Base = "/";
        public const string Home = "/home";
        public const string ManageDashboardLayouts = "/dashboards";
        public const string Users = "/users";
        public const string Tenants = "/tenants";
        public const string AddTenant = "/tenants/add";
        public const string ConfigureHeaderPage = "/header-config";
        public const string NotificationManagement = "/notifications";
        public const string CategoriesLayout = "/categories";
        public const string BrandsLayout = "/brands";
        public const string UnitsLayout = "/units";
        public const string Transactions = "/transactions";
        public const string Reports = "/reports";
        public const string UnderDevelopment = "/underdevelopment";
        public const string Discount = "/discounts";
        public const string LocationLayout = "/locations";
        public const string Help = "/help";
        public const string DeviceConfig = "/device-config";
        public const string ManageQuantityAndPrice = "/items-quantity-adjustment";
    }

    public static class Actions
    { 
        public const string View = "view";
        public const string Edit = "edit";
    }
}