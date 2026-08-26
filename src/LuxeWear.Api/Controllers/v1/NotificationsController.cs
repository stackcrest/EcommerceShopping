using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Notifications;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(INotificationService notifications, ICurrentUserService currentUser)
    {
        _notifications = notifications;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NotificationDto>>>> List(
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<IReadOnlyList<NotificationDto>>.Fail("Unauthorized."));

        return this.ToActionResult(await _notifications.GetUserNotificationsAsync(
            _currentUser.UserId, unreadOnly, cancellationToken));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiResponse>> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse.Fail("Unauthorized."));

        return this.ToActionResult(await _notifications.MarkAsReadAsync(id, _currentUser.UserId, cancellationToken));
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponse>> MarkAllRead(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse.Fail("Unauthorized."));

        return this.ToActionResult(await _notifications.MarkAllAsReadAsync(_currentUser.UserId, cancellationToken));
    }
}
