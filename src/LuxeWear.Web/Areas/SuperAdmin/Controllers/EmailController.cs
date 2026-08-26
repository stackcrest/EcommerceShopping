using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class EmailController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IConfiguration _configuration;

    public EmailController(ICmsService cmsService, IConfiguration configuration)
    {
        _cmsService = cmsService;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var email = (settings.Data ?? Array.Empty<WebsiteSettingDto>())
            .Where(s => string.Equals(s.Group, "Email", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Smtp", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Email", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (email.Count == 0)
        {
            email =
            [
                new WebsiteSettingDto { Key = "SmtpHost", Value = _configuration["Email:SmtpHost"] ?? "", Group = "Email" },
                new WebsiteSettingDto { Key = "SmtpPort", Value = _configuration["Email:SmtpPort"] ?? "587", Group = "Email" },
                new WebsiteSettingDto { Key = "SmtpFrom", Value = _configuration["Email:From"] ?? "noreply@luxewear.com", Group = "Email" },
                new WebsiteSettingDto { Key = "SmtpUsername", Value = _configuration["Email:Username"] ?? "", Group = "Email" }
            ];
        }

        ViewBag.ConfigHost = _configuration["Email:SmtpHost"];
        ViewBag.ConfigFrom = _configuration["Email:From"];
        return View(email);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(List<WebsiteSettingDto> settings, CancellationToken cancellationToken)
    {
        foreach (var s in settings ?? new List<WebsiteSettingDto>())
            s.Group ??= "Email";

        var result = await _cmsService.UpdateWebsiteSettingsAsync(settings ?? new List<WebsiteSettingDto>(), cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Email settings saved." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
