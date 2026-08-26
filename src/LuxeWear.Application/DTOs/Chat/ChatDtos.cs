using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.DTOs.Chat;

public class ChatRoomDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? AssignedAdminId { get; set; }
    public string? Subject { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? LastMessageAt { get; set; }
    public bool IsUserOnline { get; set; }
    public bool IsAdminOnline { get; set; }
    public int UnreadCount { get; set; }
    public List<ChatMessageDto> Messages { get; set; } = new();
}

public class ChatMessageDto
{
    public Guid Id { get; set; }
    public Guid ChatRoomId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public ChatMessageType MessageType { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public Guid? ProductId { get; set; }
    public bool IsRead { get; set; }
    public DateTime SentAt { get; set; }
}

public class SendMessageDto
{
    public Guid? ChatRoomId { get; set; }
    public string Content { get; set; } = string.Empty;
    public ChatMessageType MessageType { get; set; } = ChatMessageType.Text;
    public string? AttachmentUrl { get; set; }
    public Guid? ProductId { get; set; }
    public string? Subject { get; set; }
}
