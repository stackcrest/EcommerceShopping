using System.Diagnostics;
using System.Security.Claims;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Infrastructure.Identity;
using LuxeWear.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Controllers;

public class HomeController : Controller
{
    private readonly ICmsService _cmsService;
    private readonly IEmailService _emailService;
    private readonly IMemoryCache _cache;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        ICmsService cmsService,
        IEmailService emailService,
        IMemoryCache cache,
        UserManager<ApplicationUser> userManager,
        ILogger<HomeController> logger)
    {
        _cmsService = cmsService;
        _emailService = emailService;
        _cache = cache;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _cmsService.GetHomepageAsync(cancellationToken);
        return View(result.Data ?? new HomepageDto());
    }

    public IActionResult About() => View();

    [HttpGet]
    public async Task<IActionResult> Contact(CancellationToken cancellationToken)
    {
        await PopulateWhatsAppAsync(cancellationToken);
        return View(new ContactFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactFormModel model, CancellationToken cancellationToken)
    {
        await PopulateWhatsAppAsync(cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _emailService.SendAsync(
                "hello@luxewear.com",
                $"Contact: {model.Subject}",
                $"<p><strong>{model.Name}</strong> ({model.Email})</p><p>{model.Message}</p>",
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Contact form email failed");
        }

        TempData["Toast"] = "Thank you — we’ll be in touch shortly.";
        return RedirectToAction(nameof(Contact));
    }

    private async Task PopulateWhatsAppAsync(CancellationToken cancellationToken)
    {
        var settings = await _cache.GetOrCreateAsync("lw:whatsapp-settings", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var result = await _cmsService.GetWebsiteSettingsAsync(cancellationToken);
            return WhatsAppSettingsDto.FromSettings(result.Data ?? Array.Empty<WebsiteSettingDto>());
        }) ?? new WhatsAppSettingsDto();

        var isSignedIn = User.Identity?.IsAuthenticated == true;
        var audienceOk = isSignedIn ? settings.ShowForLoggedIn : settings.ShowForGuests;
        if (!settings.IsConfigured || !audienceOk)
        {
            ViewBag.WhatsAppHref = null;
            ViewBag.WhatsAppText = null;
            return;
        }

        string? name = null;
        string? email = null;
        if (isSignedIn)
        {
            var user = await _userManager.GetUserAsync(User);
            name = user is null
                ? User.Identity?.Name
                : (string.IsNullOrWhiteSpace(user.FirstName) ? user.Email : $"{user.FirstName} {user.LastName}".Trim());
            email = user?.Email ?? User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        }

        ViewBag.WhatsAppHref = settings.BuildDeepLink(name, email);
        ViewBag.WhatsAppText = settings.ContactPageText;
        ViewBag.WhatsAppOpenInNewTab = settings.OpenInNewTab;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Newsletter(NewsletterFormModel model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model.Email))
        {
            TempData["Toast"] = "Please enter a valid email.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _emailService.SendAsync(
                model.Email.Trim(),
                "Welcome to LuxeWear",
                "<p>You’re on the list for private drops and atelier notes.</p>",
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Newsletter signup email failed");
        }

        TempData["Toast"] = "You’re subscribed.";
        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
