namespace LuxeWear.Application.DTOs.Cms;

/// <summary>
/// Typed SuperAdmin WhatsApp settings backed by WebsiteSetting Group = "WhatsApp".
/// </summary>
public class WhatsAppSettingsDto
{
    public const string GroupName = "WhatsApp";

    public bool Enabled { get; set; }
    public bool ShowForGuests { get; set; } = true;
    public bool ShowForLoggedIn { get; set; } = true;
    public string PhoneNumber { get; set; } = "";
    public string DisplayName { get; set; } = "WhatsApp";
    public string DefaultMessage { get; set; } = "Hi LuxeWear, I need help with…";
    public string LoggedInMessageTemplate { get; set; } =
        "Hi LuxeWear, I'm {Name} ({Email}). I need help with…";
    public string FabLabel { get; set; } = "WhatsApp";
    public string ContactPageText { get; set; } = "Chat with us on WhatsApp for faster support.";
    public bool OpenInNewTab { get; set; } = true;

    public static IReadOnlyList<(string Key, string DefaultValue, string Description)> Definitions { get; } =
    [
        ("WhatsAppEnabled", "false", "Show WhatsApp connect widget on the storefront"),
        ("WhatsAppShowForGuests", "true", "Allow public / guest visitors to open WhatsApp"),
        ("WhatsAppShowForLoggedIn", "true", "Allow signed-in customers to open WhatsApp"),
        ("WhatsAppPhoneNumber", "", "Business WhatsApp number in international format without + (e.g. 919876543210)"),
        ("WhatsAppDisplayName", "WhatsApp", "Display name shown near the widget"),
        ("WhatsAppDefaultMessage", "Hi LuxeWear, I need help with…", "Prefilled message for guests"),
        ("WhatsAppLoggedInMessageTemplate", "Hi LuxeWear, I'm {Name} ({Email}). I need help with…", "Prefilled message for signed-in users. Tokens: {Name}, {Email}"),
        ("WhatsAppFabLabel", "WhatsApp", "Floating button label"),
        ("WhatsAppContactPageText", "Chat with us on WhatsApp for faster support.", "Text shown on Contact page"),
        ("WhatsAppOpenInNewTab", "true", "Open WhatsApp in a new tab / app window")
    ];

    public static WhatsAppSettingsDto FromSettings(IEnumerable<WebsiteSettingDto> settings)
    {
        var map = settings
            .Where(s => string.Equals(s.Group, GroupName, StringComparison.OrdinalIgnoreCase)
                        || s.Key.StartsWith("WhatsApp", StringComparison.OrdinalIgnoreCase))
            .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Value ?? "", StringComparer.OrdinalIgnoreCase);

        string Get(string key, string fallback = "") =>
            map.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

        bool GetBool(string key, bool fallback = false) =>
            bool.TryParse(Get(key, fallback ? "true" : "false"), out var b) ? b : fallback;

        return new WhatsAppSettingsDto
        {
            Enabled = GetBool("WhatsAppEnabled"),
            ShowForGuests = GetBool("WhatsAppShowForGuests", true),
            ShowForLoggedIn = GetBool("WhatsAppShowForLoggedIn", true),
            PhoneNumber = DigitsOnly(Get("WhatsAppPhoneNumber")),
            DisplayName = Get("WhatsAppDisplayName", "WhatsApp"),
            DefaultMessage = Get("WhatsAppDefaultMessage", "Hi LuxeWear, I need help with…"),
            LoggedInMessageTemplate = Get("WhatsAppLoggedInMessageTemplate",
                "Hi LuxeWear, I'm {Name} ({Email}). I need help with…"),
            FabLabel = Get("WhatsAppFabLabel", "WhatsApp"),
            ContactPageText = Get("WhatsAppContactPageText", "Chat with us on WhatsApp for faster support."),
            OpenInNewTab = GetBool("WhatsAppOpenInNewTab", true)
        };
    }

    public List<WebsiteSettingDto> ToSettings() =>
    [
        Setting("WhatsAppEnabled", Enabled ? "true" : "false", "Show WhatsApp connect widget on the storefront"),
        Setting("WhatsAppShowForGuests", ShowForGuests ? "true" : "false", "Allow public / guest visitors to open WhatsApp"),
        Setting("WhatsAppShowForLoggedIn", ShowForLoggedIn ? "true" : "false", "Allow signed-in customers to open WhatsApp"),
        Setting("WhatsAppPhoneNumber", DigitsOnly(PhoneNumber), "Business WhatsApp number in international format without +"),
        Setting("WhatsAppDisplayName", DisplayName, "Display name shown near the widget"),
        Setting("WhatsAppDefaultMessage", DefaultMessage, "Prefilled message for guests"),
        Setting("WhatsAppLoggedInMessageTemplate", LoggedInMessageTemplate, "Prefilled message for signed-in users"),
        Setting("WhatsAppFabLabel", FabLabel, "Floating button label"),
        Setting("WhatsAppContactPageText", ContactPageText, "Text shown on Contact page"),
        Setting("WhatsAppOpenInNewTab", OpenInNewTab ? "true" : "false", "Open WhatsApp in a new tab / app window")
    ];

    public string BuildDeepLink(string? name = null, string? email = null)
    {
        var phone = DigitsOnly(PhoneNumber);
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        var message = string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(email)
            ? DefaultMessage
            : (LoggedInMessageTemplate ?? DefaultMessage)
                .Replace("{Name}", string.IsNullOrWhiteSpace(name) ? "there" : name.Trim(), StringComparison.OrdinalIgnoreCase)
                .Replace("{Email}", string.IsNullOrWhiteSpace(email) ? "" : email.Trim(), StringComparison.OrdinalIgnoreCase);

        var encoded = Uri.EscapeDataString(message?.Trim() ?? string.Empty);
        return string.IsNullOrEmpty(encoded)
            ? $"https://wa.me/{phone}"
            : $"https://wa.me/{phone}?text={encoded}";
    }

    public bool IsConfigured =>
        Enabled && !string.IsNullOrWhiteSpace(DigitsOnly(PhoneNumber));

    public static string DigitsOnly(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : new string(value.Where(char.IsDigit).ToArray());

    private static WebsiteSettingDto Setting(string key, string? value, string description) => new()
    {
        Key = key,
        Value = value?.Trim() ?? string.Empty,
        Group = GroupName,
        Description = description
    };
}
