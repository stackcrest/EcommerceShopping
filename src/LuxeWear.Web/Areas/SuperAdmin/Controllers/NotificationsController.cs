using LuxeWear.Application.DTOs.Notifications;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Enums;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class NotificationsController : Controller
{
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationsController(INotificationService notificationService, UserManager<ApplicationUser> userManager)
    {
        _notificationService = notificationService;
        _userManager = userManager;
    }

    public IActionResult Index() => View(new BroadcastNotificationVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Broadcast(BroadcastNotificationVm model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.Message))
        {
            TempData["Error"] = "Title and message are required.";
            return View("Index", model);
        }

        var users = await _userManager.Users.Where(u => u.IsActive).Select(u => u.Id).ToListAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(model.TargetUserId))
            users = users.Where(id => id == model.TargetUserId).ToList();

        var count = 0;
        foreach (var userId in users.Take(500))
        {
            var result = await _notificationService.CreateAsync(new CreateNotificationDto
            {
                UserId = userId,
                Title = model.Title.Trim(),
                Message = model.Message.Trim(),
                Type = model.Type,
                LinkUrl = model.LinkUrl
            }, cancellationToken);
            if (result.Success) count++;
        }

        TempData["Success"] = $"Broadcast sent to {count} user(s).";
        return RedirectToAction(nameof(Index));
    }
}

public class BroadcastNotificationVm
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; } = NotificationType.System;
    public string? LinkUrl { get; set; }
    public string? TargetUserId { get; set; }
}
