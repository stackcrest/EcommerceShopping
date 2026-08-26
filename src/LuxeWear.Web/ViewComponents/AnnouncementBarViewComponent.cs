using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.ViewComponents;

public class AnnouncementBarViewComponent : ViewComponent
{
    public const string CacheKey = "lw:announcement-bar";

    private readonly ICmsService _cmsService;
    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;

    public AnnouncementBarViewComponent(ICmsService cmsService, ApplicationDbContext db, IMemoryCache cache)
    {
        _cmsService = cmsService;
        _db = db;
        _cache = cache;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
            return await LoadAsync();
        });

        if (model is null || !model.Enabled || string.IsNullOrWhiteSpace(model.Message))
            return Content(string.Empty);

        return View(model);
    }

    private async Task<AnnouncementBarModel> LoadAsync()
    {
        var settingsResult = await _cmsService.GetWebsiteSettingsAsync();
        var map = (settingsResult.Data ?? Array.Empty<WebsiteSettingDto>())
            .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Value ?? "", StringComparer.OrdinalIgnoreCase);

        var enabled = !map.TryGetValue("AnnouncementEnabled", out var enabledRaw)
                      || !bool.TryParse(enabledRaw, out var flag)
                      || flag;

        if (!enabled)
            return new AnnouncementBarModel { Enabled = false };

        var now = DateTime.UtcNow;
        var active = await _db.Announcements
            .AsNoTracking()
            .Where(a => !a.IsDeleted && a.IsActive)
            .Where(a => a.StartDate == null || a.StartDate <= now)
            .Where(a => a.EndDate == null || a.EndDate >= now)
            .OrderByDescending(a => a.UpdatedAt ?? a.CreatedAt)
            .FirstOrDefaultAsync();

        if (active is not null)
        {
            return new AnnouncementBarModel
            {
                Enabled = true,
                Message = active.Message,
                LinkUrl = active.LinkUrl,
                BackgroundColor = string.IsNullOrWhiteSpace(active.BackgroundColor) ? "#1A1A1A" : active.BackgroundColor!,
                TextColor = string.IsNullOrWhiteSpace(active.TextColor) ? "#F8F5F0" : active.TextColor!
            };
        }

        map.TryGetValue("AnnouncementText", out var fallbackText);
        if (string.IsNullOrWhiteSpace(fallbackText))
            return new AnnouncementBarModel { Enabled = false };

        return new AnnouncementBarModel
        {
            Enabled = true,
            Message = fallbackText.Trim(),
            BackgroundColor = "#1A1A1A",
            TextColor = "#F8F5F0"
        };
    }
}

public class AnnouncementBarModel
{
    public bool Enabled { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public string BackgroundColor { get; set; } = "#1A1A1A";
    public string TextColor { get; set; } = "#F8F5F0";
}
