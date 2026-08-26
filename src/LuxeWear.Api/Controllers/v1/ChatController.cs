using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Chat;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chat;
    private readonly ICurrentUserService _currentUser;

    public ChatController(IChatService chat, ICurrentUserService currentUser)
    {
        _chat = chat;
        _currentUser = currentUser;
    }

    [HttpPost("rooms")]
    public async Task<ActionResult<ApiResponse<ChatRoomDto>>> GetOrCreateRoom(
        [FromBody] CreateRoomRequest? request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<ChatRoomDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _chat.GetOrCreateRoomAsync(
            _currentUser.UserId, request?.Subject, cancellationToken));
    }

    [HttpGet("rooms/{roomId:guid}")]
    public async Task<ActionResult<ApiResponse<ChatRoomDto>>> GetRoom(
        Guid roomId,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _chat.GetRoomAsync(roomId, cancellationToken));

    [HttpGet("rooms/{roomId:guid}/messages")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ChatMessageDto>>>> GetMessages(
        Guid roomId,
        CancellationToken cancellationToken)
    {
        var result = await _chat.GetRoomAsync(roomId, cancellationToken);
        if (!result.Success || result.Data is null)
            return this.ToActionResult(Result<IReadOnlyList<ChatMessageDto>>.Failure(
                result.Message ?? "Room not found.", result.Errors.ToArray()));

        return Ok(ApiResponse<IReadOnlyList<ChatMessageDto>>.Ok(result.Data.Messages));
    }

    [HttpPost("messages")]
    public async Task<ActionResult<ApiResponse<ChatMessageDto>>> Send(
        [FromBody] SendMessageDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<ChatMessageDto>.Fail("Unauthorized."));

        var senderName = _currentUser.Email ?? _currentUser.UserId;
        return this.ToActionResult(await _chat.SendMessageAsync(
            _currentUser.UserId, senderName, dto, cancellationToken));
    }

    [HttpPost("rooms/{roomId:guid}/read")]
    public async Task<ActionResult<ApiResponse>> MarkRead(Guid roomId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse.Fail("Unauthorized."));

        return this.ToActionResult(await _chat.MarkMessagesReadAsync(roomId, _currentUser.UserId, cancellationToken));
    }
}

public class CreateRoomRequest
{
    public string? Subject { get; set; }
}
