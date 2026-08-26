using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Chat;

public class ChatRoom : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string? AssignedAdminId { get; set; }
    public string? Subject { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime? LastMessageAt { get; set; }
    public bool IsUserOnline { get; set; }
    public bool IsAdminOnline { get; set; }

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
