using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Admin;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.DTOs.Chat;
using LuxeWear.Application.DTOs.Notifications;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<Result<DashboardStatsDto>> GetStatsAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<SalesChartDto>>> GetSalesChartAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}

public interface IInventoryService
{
    Task<Result<IReadOnlyList<ProductListDto>>> GetLowStockAsync(CancellationToken cancellationToken = default);
    Task<Result> AdjustStockAsync(Guid productId, Guid? variantId, int quantityDelta, string? notes = null, CancellationToken cancellationToken = default);
}

public interface ICommissionService
{
    Task<Result<decimal>> CalculateForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CommissionReportDto>>> GetReportAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<Result<NotificationDto>> CreateAsync(CreateNotificationDto dto, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<NotificationDto>>> GetUserNotificationsAsync(string userId, bool unreadOnly = false, CancellationToken cancellationToken = default);
    Task<Result> MarkAsReadAsync(Guid notificationId, string userId, CancellationToken cancellationToken = default);
    Task<Result> MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default);
}

public interface IChatService
{
    Task<Result<IReadOnlyList<ChatRoomDto>>> GetAllRoomsAsync(CancellationToken cancellationToken = default);
    Task<Result<ChatRoomDto>> GetOrCreateRoomAsync(string userId, string? subject = null, CancellationToken cancellationToken = default);
    Task<Result<ChatMessageDto>> SendMessageAsync(string senderId, string senderName, SendMessageDto dto, CancellationToken cancellationToken = default);
    Task<Result<ChatRoomDto>> GetRoomAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<Result> MarkMessagesReadAsync(Guid roomId, string userId, CancellationToken cancellationToken = default);
}

public interface IReviewService
{
    Task<Result<ProductReviewDto>> CreateAsync(string userId, ReviewCreateDto dto, CancellationToken cancellationToken = default);
    Task<Result<ProductReviewDto>> ModerateAsync(Guid reviewId, bool approve, string? adminReply = null, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ProductReviewDto>>> GetByProductAsync(Guid productId, bool approvedOnly = true, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<ProductReviewDto>>> GetAllAsync(bool? approved = null, CancellationToken cancellationToken = default);
}

public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}

public interface IFileStorageService
{
    Task<string> UploadAsync(Stream content, string fileName, string contentType, string folder, CancellationToken cancellationToken = default);
    Task DeleteAsync(string filePath, CancellationToken cancellationToken = default);
}

public interface ICurrentUserService
{
    string? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
    IEnumerable<string> Roles { get; }
}
