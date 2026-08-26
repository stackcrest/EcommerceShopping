using System.Security.Claims;
using LuxeWear.Application.DTOs.Chat;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LuxeWear.Web.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatService _chatService;

    public ChatHub(IChatService chatService)
    {
        _chatService = chatService;
    }

    public async Task JoinRoom(Guid roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(roomId));
    }

    public async Task LeaveRoom(Guid roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, RoomGroup(roomId));
    }

    public async Task SendMessage(Guid roomId, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return;

        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return;

        var name = Context.User?.Identity?.Name
            ?? Context.User?.FindFirstValue(ClaimTypes.Email)
            ?? "Guest";

        var result = await _chatService.SendMessageAsync(userId, name, new SendMessageDto
        {
            ChatRoomId = roomId,
            Content = content.Trim()
        });

        if (!result.Success || result.Data is null)
        {
            await Clients.Caller.SendAsync("Error", result.Message ?? "Unable to send message.");
            return;
        }

        await Clients.Group(RoomGroup(roomId)).SendAsync("ReceiveMessage", result.Data);
    }

    public async Task Typing(Guid roomId, bool isTyping)
    {
        var name = Context.User?.Identity?.Name ?? "Someone";
        await Clients.OthersInGroup(RoomGroup(roomId)).SendAsync("UserTyping", name, isTyping);
    }

    public async Task MarkRead(Guid roomId)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return;

        await _chatService.MarkMessagesReadAsync(roomId, userId);
        await Clients.Group(RoomGroup(roomId)).SendAsync("MessagesRead", roomId, userId);
    }

    private static string RoomGroup(Guid roomId) => $"chat-{roomId:N}";
}
