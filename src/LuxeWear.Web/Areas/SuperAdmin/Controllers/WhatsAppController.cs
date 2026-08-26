using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class WhatsAppController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IMemoryCache _cache;

    public WhatsAppController(ICmsService cmsService, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _cache = cache;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await LoadAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(WhatsAppSettingsDto model, CancellationToken cancellationToken)
    {
        if (model is null)
        {
            TempData["Error"] = "Invalid WhatsApp settings.";
            return RedirectToAction(nameof(Index));
        }

        model.PhoneNumber = WhatsAppSettingsDto.DigitsOnly(model.PhoneNumber);
        model.DisplayName = string.IsNullOrWhiteSpace(model.DisplayName) ? "WhatsApp" : model.DisplayName.Trim();
        model.FabLabel = string.IsNullOrWhiteSpace(model.FabLabel) ? "WhatsApp" : model.FabLabel.Trim();
        model.DefaultMessage = model.DefaultMessage?.Trim() ?? string.Empty;
        model.LoggedInMessageTemplate = model.LoggedInMessageTemplate?.Trim() ?? string.Empty;
        model.ContactPageText = model.ContactPageText?.Trim() ?? string.Empty;

        if (model.Enabled && string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            TempData["Error"] = "Enter a WhatsApp business number before enabling the widget.";
            return View(model);
        }

        if (model.Enabled && model.PhoneNumber.Length < 10)
        {
            TempData["Error"] = "WhatsApp number looks too short. Use full international digits (country code + number).";
            return View(model);
        }

        var result = await _cmsService.UpdateWebsiteSettingsAsync(model.ToSettings(), cancellationToken);
        if (result.Success)
            _cache.Remove("lw:whatsapp-settings");

        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "WhatsApp settings saved." : result.Message ?? "Unable to save WhatsApp settings.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<WhatsAppSettingsDto> LoadAsync(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var all = settings.Data ?? Array.Empty<WebsiteSettingDto>();
        var existingKeys = all
            .Where(s => string.Equals(s.Group, WhatsAppSettingsDto.GroupName, StringComparison.OrdinalIgnoreCase)
                        || s.Key.StartsWith("WhatsApp", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = WhatsAppSettingsDto.Definitions
            .Where(d => !existingKeys.Contains(d.Key))
            .Select(d => new WebsiteSettingDto
            {
                Key = d.Key,
                Value = d.DefaultValue,
                Group = WhatsAppSettingsDto.GroupName,
                Description = d.Description
            })
            .ToList();

        if (missing.Count > 0)
            await _cmsService.UpdateWebsiteSettingsAsync(missing, cancellationToken);

        settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        return WhatsAppSettingsDto.FromSettings(settings.Data ?? Array.Empty<WebsiteSettingDto>());
    }
}
