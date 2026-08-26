using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LuxeWear.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    public async Task JoinRoom(string roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
    }

    public async Task LeaveRoom(string roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
    }

    public async Task SendToRoom(string roomId, string message)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        var name = Context.User?.FindFirstValue(ClaimTypes.Email) ?? userId;
        await Clients.Group(roomId).SendAsync("ReceiveMessage", userId, name, message, DateTime.UtcNow);
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");

        await base.OnConnectedAsync();
    }
}
