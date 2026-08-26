namespace LuxeWear.Domain.Constants;

/// <summary>
/// Admin / SuperAdmin menu section keys used for dynamic role permissions.
/// </summary>
public static class AdminMenuSections
{
    public const string ClaimType = "MenuAccess";

    // Admin area
    public const string Dashboard = "Admin.Dashboard";
    public const string Products = "Admin.Products";
    public const string Categories = "Admin.Categories";
    public const string Brands = "Admin.Brands";
    public const string Collections = "Admin.Collections";
    public const string Orders = "Admin.Orders";
    public const string Customers = "Admin.Customers";
    public const string Coupons = "Admin.Coupons";
    public const string Inventory = "Admin.Inventory";
    public const string Reports = "Admin.Reports";
    public const string Reviews = "Admin.Reviews";
    public const string Chat = "Admin.Chat";

    // SuperAdmin area
    public const string SaDashboard = "SuperAdmin.Dashboard";
    public const string SaSettings = "SuperAdmin.Settings";
    public const string SaThemes = "SuperAdmin.Themes";
    public const string SaBranding = "SuperAdmin.Branding";
    public const string SaNavigation = "SuperAdmin.Navigation";
    public const string SaCms = "SuperAdmin.Cms";
    public const string SaBanners = "SuperAdmin.Banners";
    public const string SaBlog = "SuperAdmin.Blog";
    public const string SaAnnouncements = "SuperAdmin.Announcements";
    public const string SaSeo = "SuperAdmin.Seo";
    public const string SaWhatsApp = "SuperAdmin.WhatsApp";
    public const string SaUsers = "SuperAdmin.Users";
    public const string SaRoles = "SuperAdmin.Roles";
    public const string SaMenuAccess = "SuperAdmin.MenuAccess";
    public const string SaCommission = "SuperAdmin.Commission";
    public const string SaInvoices = "SuperAdmin.Invoices";
    public const string SaShipping = "SuperAdmin.Shipping";
    public const string SaPayments = "SuperAdmin.Payments";
    public const string SaPromotions = "SuperAdmin.Promotions";
    public const string SaEmail = "SuperAdmin.Email";
    public const string SaNotifications = "SuperAdmin.Notifications";
    public const string SaAuditLogs = "SuperAdmin.AuditLogs";
    public const string SaApi = "SuperAdmin.Api";
    public const string SaBackup = "SuperAdmin.Backup";
    public const string SaMaintenance = "SuperAdmin.Maintenance";
    public const string SaHomepageLayout = "SuperAdmin.HomepageLayout";

    public static IReadOnlyList<(string Key, string Name, string Area, string Icon)> All { get; } =
    [
        (Dashboard, "Dashboard", "Admin", "speedometer2"),
        (Products, "Products", "Admin", "box-seam"),
        (Categories, "Categories", "Admin", "folder"),
        (Brands, "Brands", "Admin", "award"),
        (Collections, "Collections", "Admin", "collection"),
        (Orders, "Orders", "Admin", "receipt"),
        (Customers, "Customers", "Admin", "people"),
        (Coupons, "Coupons", "Admin", "percent"),
        (Inventory, "Inventory", "Admin", "archive"),
        (Reports, "Reports", "Admin", "bar-chart"),
        (Reviews, "Reviews", "Admin", "star"),
        (Chat, "Live Chat", "Admin", "chat-dots"),
        (SaDashboard, "Dashboard", "SuperAdmin", "speedometer2"),
        (SaSettings, "Settings", "SuperAdmin", "gear"),
        (SaThemes, "UI Designer", "SuperAdmin", "palette2"),
        (SaBranding, "Brand Identity", "SuperAdmin", "badge-ad"),
        (SaNavigation, "Navigation", "SuperAdmin", "menu-button-wide"),
        (SaCms, "CMS Pages", "SuperAdmin", "file-earmark-text"),
        (SaBanners, "Banners & Sliders", "SuperAdmin", "image"),
        (SaBlog, "Blog", "SuperAdmin", "journal-richtext"),
        (SaAnnouncements, "Announcements", "SuperAdmin", "megaphone"),
        (SaHomepageLayout, "Homepage Layout", "SuperAdmin", "layout-wtf"),
        (SaSeo, "SEO Management", "SuperAdmin", "search"),
        (SaWhatsApp, "WhatsApp", "SuperAdmin", "whatsapp"),
        (SaUsers, "User Management", "SuperAdmin", "people"),
        (SaRoles, "Roles & Permissions", "SuperAdmin", "person-badge"),
        (SaMenuAccess, "Menu Access", "SuperAdmin", "shield-lock"),
        (SaCommission, "Commission", "SuperAdmin", "percent"),
        (SaInvoices, "Invoices", "SuperAdmin", "receipt-cutoff"),
        (SaShipping, "Shipping Providers", "SuperAdmin", "truck"),
        (SaPayments, "Payment Gateways", "SuperAdmin", "credit-card"),
        (SaPromotions, "Promotions", "SuperAdmin", "tags"),
        (SaEmail, "Email Templates", "SuperAdmin", "envelope"),
        (SaNotifications, "Notifications", "SuperAdmin", "bell"),
        (SaAuditLogs, "Audit Logs", "SuperAdmin", "journal-text"),
        (SaApi, "API Management", "SuperAdmin", "plug"),
        (SaBackup, "Backup & Restore", "SuperAdmin", "database"),
        (SaMaintenance, "Maintenance Mode", "SuperAdmin", "tools")
    ];

    public static string Encode(bool canRead, bool canWrite) =>
        $"{(canRead ? "R" : "")}{(canWrite ? "W" : "")}";

    public static (bool CanRead, bool CanWrite) Decode(string? value)
    {
        value ??= string.Empty;
        return (value.Contains('R'), value.Contains('W'));
    }
}
