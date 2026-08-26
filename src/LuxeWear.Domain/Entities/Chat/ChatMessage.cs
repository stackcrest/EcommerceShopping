using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Chat;

public class ChatMessage : BaseEntity
{
    public Guid ChatRoomId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public ChatMessageType MessageType { get; set; } = ChatMessageType.Text;
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public Guid? ProductId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public ChatRoom? ChatRoom { get; set; }
    public Product? Product { get; set; }
}
