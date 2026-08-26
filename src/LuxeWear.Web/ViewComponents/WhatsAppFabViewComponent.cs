using System.Security.Claims;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.ViewComponents;

public class WhatsAppFabViewComponent : ViewComponent
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;
    private readonly UserManager<ApplicationUser> _userManager;

    public WhatsAppFabViewComponent(
        ICmsService cmsService,
        IMemoryCache cache,
        UserManager<ApplicationUser> userManager)
    {
        _cmsService = cmsService;
        _cache = cache;
        _userManager = userManager;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var settings = await _cache.GetOrCreateAsync("lw:whatsapp-settings", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var result = await _cmsService.GetWebsiteSettingsAsync();
            return WhatsAppSettingsDto.FromSettings(result.Data ?? Array.Empty<WebsiteSettingDto>());
        }) ?? new WhatsAppSettingsDto();

        if (!settings.IsConfigured)
            return Content(string.Empty);

        var principal = HttpContext?.User;
        var isSignedIn = principal?.Identity?.IsAuthenticated == true;
        if (isSignedIn && !settings.ShowForLoggedIn)
            return Content(string.Empty);
        if (!isSignedIn && !settings.ShowForGuests)
            return Content(string.Empty);

        string? name = null;
        string? email = null;
        if (isSignedIn && principal is not null)
        {
            var user = await _userManager.GetUserAsync(principal);
            if (user != null)
            {
                name = string.IsNullOrWhiteSpace(user.FirstName)
                    ? user.Email
                    : $"{user.FirstName} {user.LastName}".Trim();
                email = user.Email;
            }
            else
            {
                email = principal.FindFirstValue(ClaimTypes.Email)
                        ?? principal.Identity?.Name;
                name = email;
            }
        }

        var href = settings.BuildDeepLink(name, email);
        if (string.IsNullOrWhiteSpace(href))
            return Content(string.Empty);

        return View(new WhatsAppFabModel
        {
            Href = href,
            Label = string.IsNullOrWhiteSpace(settings.FabLabel) ? "WhatsApp" : settings.FabLabel,
            DisplayName = settings.DisplayName,
            OpenInNewTab = settings.OpenInNewTab,
            IsSignedIn = isSignedIn
        });
    }
}

public class WhatsAppFabModel
{
    public string Href { get; set; } = string.Empty;
    public string Label { get; set; } = "WhatsApp";
    public string DisplayName { get; set; } = "WhatsApp";
    public bool OpenInNewTab { get; set; } = true;
    public bool IsSignedIn { get; set; }
}
