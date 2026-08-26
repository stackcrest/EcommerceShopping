using System.Text.Json;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class BackupController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICmsService _cmsService;

    public BackupController(ApplicationDbContext db, ICmsService cmsService)
    {
        _db = db;
        _cmsService = cmsService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewBag.ProductCount = await _db.Products.CountAsync(p => !p.IsDeleted, cancellationToken);
        ViewBag.OrderCount = await _db.Orders.CountAsync(o => !o.IsDeleted, cancellationToken);
        ViewBag.UserCount = await _db.Users.CountAsync(cancellationToken);
        ViewBag.PageCount = await _db.CmsPages.CountAsync(p => !p.IsDeleted, cancellationToken);
        ViewBag.BannerCount = await _db.Banners.CountAsync(b => !b.IsDeleted, cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExportSettings(CancellationToken cancellationToken)
    {
        var settings = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
        var themes = await _cmsService.GetThemeSettingsAsync(cancellationToken);
        var payload = new
        {
            ExportedAt = DateTime.UtcNow,
            WebsiteSettings = settings.Data,
            ThemeSettings = themes.Data,
            Counts = new
            {
                Products = await _db.Products.CountAsync(p => !p.IsDeleted, cancellationToken),
                Orders = await _db.Orders.CountAsync(o => !o.IsDeleted, cancellationToken),
                Users = await _db.Users.CountAsync(cancellationToken),
                Pages = await _db.CmsPages.CountAsync(p => !p.IsDeleted, cancellationToken)
            }
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        return File(bytes, "application/json", $"luxewear-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
    }
}
