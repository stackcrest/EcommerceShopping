using System.Security.Claims;
using LuxeWear.Application.DTOs.Chat;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class ChatController : Controller
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _chatService.GetAllRoomsAsync(cancellationToken);
        return View(result.Data ?? Array.Empty<ChatRoomDto>());
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await _chatService.GetRoomAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.Message ?? "Chat room not found.";
            return RedirectToAction(nameof(Index));
        }

        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(adminId))
            await _chatService.MarkMessagesReadAsync(id, adminId, cancellationToken);

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(Guid roomId, string content, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Message cannot be empty.";
            return RedirectToAction(nameof(Details), new { id = roomId });
        }

        var senderId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "admin";
        var senderName = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "Admin";

        var result = await _chatService.SendMessageAsync(senderId, senderName, new SendMessageDto
        {
            ChatRoomId = roomId,
            Content = content.Trim()
        }, cancellationToken);

        if (!result.Success)
            TempData["Error"] = result.Message;
        else
            TempData["Success"] = "Message sent.";

        return RedirectToAction(nameof(Details), new { id = roomId });
    }
}
