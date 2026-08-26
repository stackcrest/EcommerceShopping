using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.DTOs.Shopping;

namespace LuxeWear.Application.Interfaces;

public interface IOrderService
{
    Task<Result<OrderDetailDto>> CreateFromCartAsync(string userId, PlaceOrderDto dto, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<OrderDto>>> GetUserOrdersAsync(string userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<OrderDto>>> GetAllAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> UpdateStatusAsync(OrderStatusUpdateDto dto, string changedBy, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> CancelAsync(Guid orderId, string userId, string? reason, bool isAdmin = false, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<OrderTimelineDto>>> GetTimelineAsync(Guid orderId, CancellationToken cancellationToken = default);
}

public interface IInvoiceService
{
    Task<Result<InvoiceDto>> GenerateAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> GetByInvoiceNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default);
}
