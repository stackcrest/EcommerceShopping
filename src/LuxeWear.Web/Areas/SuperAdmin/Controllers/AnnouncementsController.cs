using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Entities.Cms;
using LuxeWear.Domain.Enums;
using LuxeWear.Infrastructure.Data;
using LuxeWear.Web.Authorization;
using LuxeWear.Web.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
[Authorize(Policy = MenuAccessPolicies.Prefix + AdminMenuSections.SaAnnouncements)]
public class AnnouncementsController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IBannerService _bannerService;
    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;

    public AnnouncementsController(
        ICmsService cmsService,
        IBannerService bannerService,
        ApplicationDbContext db,
        IMemoryCache cache)
    {
        _cmsService = cmsService;
        _bannerService = bannerService;
        _db = db;
        _cache = cache;
    }

    public async Task<IActionResult> Index(Guid? editId, CancellationToken cancellationToken)
    {
        await EnsureSettingsExistAsync(cancellationToken);

        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var announcementSettings = (settings.Data ?? Array.Empty<WebsiteSettingDto>())
            .Where(s => string.Equals(s.Group, "Announcements", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Announcement", StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Key)
            .ToList();

        ViewBag.Banners = (await _bannerService.GetAllAsync(cancellationToken)).Data?
            .Where(b => b.Type == BannerType.Announcement).ToList() ?? new List<BannerDto>();
        ViewBag.Announcements = await _db.Announcements
            .AsNoTracking()
            .Where(a => !a.IsDeleted)
            .OrderByDescending(a => a.IsActive)
            .ThenByDescending(a => a.UpdatedAt ?? a.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);
        ViewBag.EditId = editId;

        return View(announcementSettings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSettings(List<WebsiteSettingDto> settings, CancellationToken cancellationToken)
    {
        foreach (var s in settings ?? new List<WebsiteSettingDto>())
            s.Group ??= "Announcements";

        var result = await _cmsService.UpdateWebsiteSettingsAsync(settings ?? new List<WebsiteSettingDto>(), cancellationToken);
        if (result.Success)
            _cache.Remove(AnnouncementBarViewComponent.CacheKey);

        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Announcement bar settings saved. Refresh the storefront to see changes." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAnnouncement(
        Guid? id,
        string message,
        bool isActive,
        string? linkUrl,
        string? backgroundColor,
        string? textColor,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            TempData["Error"] = "Message is required.";
            return RedirectToAction(nameof(Index));
        }

        message = message.Trim();
        linkUrl = string.IsNullOrWhiteSpace(linkUrl) ? null : linkUrl.Trim();
        backgroundColor = string.IsNullOrWhiteSpace(backgroundColor) ? "#1A1A1A" : backgroundColor.Trim();
        textColor = string.IsNullOrWhiteSpace(textColor) ? "#F8F5F0" : textColor.Trim();

        if (id is Guid existingId && existingId != Guid.Empty)
        {
            var entity = await _db.Announcements
                .FirstOrDefaultAsync(a => a.Id == existingId && !a.IsDeleted, cancellationToken);
            if (entity is null)
            {
                TempData["Error"] = "Announcement not found.";
                return RedirectToAction(nameof(Index));
            }

            entity.Message = message;
            entity.LinkUrl = linkUrl;
            entity.IsActive = isActive;
            entity.BackgroundColor = backgroundColor;
            entity.TextColor = textColor;
            entity.StartDate = startDate;
            entity.EndDate = endDate;
            entity.UpdatedAt = DateTime.UtcNow;
            TempData["Success"] = "Announcement updated.";
        }
        else
        {
            _db.Announcements.Add(new Announcement
            {
                Message = message,
                LinkUrl = linkUrl,
                IsActive = isActive,
                BackgroundColor = backgroundColor,
                TextColor = textColor,
                StartDate = startDate ?? DateTime.UtcNow.AddDays(-1),
                EndDate = endDate ?? DateTime.UtcNow.AddMonths(3)
            });
            TempData["Success"] = "Announcement created.";
        }

        await _db.SaveChangesAsync(cancellationToken);
        _cache.Remove(AnnouncementBarViewComponent.CacheKey);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _db.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);
        if (entity is null)
        {
            TempData["Error"] = "Announcement not found.";
            return RedirectToAction(nameof(Index));
        }

        entity.IsActive = !entity.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        _cache.Remove(AnnouncementBarViewComponent.CacheKey);

        TempData["Success"] = entity.IsActive ? "Announcement enabled." : "Announcement disabled.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _db.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);
        if (entity is null)
        {
            TempData["Error"] = "Announcement not found.";
            return RedirectToAction(nameof(Index));
        }

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        _cache.Remove(AnnouncementBarViewComponent.CacheKey);

        TempData["Success"] = "Announcement deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(Guid id) => RedirectToAction(nameof(Index), new { editId = id });

    private async Task EnsureSettingsExistAsync(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var all = settings.Data ?? Array.Empty<WebsiteSettingDto>();
        var keys = all
            .Where(s => string.Equals(s.Group, "Announcements", StringComparison.OrdinalIgnoreCase)
                        || s.Key.Contains("Announcement", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = new List<WebsiteSettingDto>();
        if (!keys.Contains("AnnouncementEnabled"))
        {
            missing.Add(new WebsiteSettingDto
            {
                Key = "AnnouncementEnabled",
                Value = "true",
                Group = "Announcements",
                Description = "Show the sitewide announcement bar"
            });
        }

        if (!keys.Contains("AnnouncementText"))
        {
            missing.Add(new WebsiteSettingDto
            {
                Key = "AnnouncementText",
                Value = "",
                Group = "Announcements",
                Description = "Fallback announcement text when no active announcement record exists"
            });
        }

        if (missing.Count > 0)
            await _cmsService.UpdateWebsiteSettingsAsync(missing, cancellationToken);
    }
}
