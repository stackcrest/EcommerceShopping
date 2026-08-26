using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Orders;
using LuxeWear.Application.DTOs.Shopping;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly ICurrentUserService _currentUser;

    public OrdersController(IOrderService orders, ICurrentUserService currentUser)
    {
        _orders = orders;
        _currentUser = currentUser;
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> Place(
        [FromBody] PlaceOrderDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<OrderDetailDto>.Fail("Unauthorized."));

        if (_currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.SuperAdmin))
            return BadRequest(ApiResponse<OrderDetailDto>.Fail("Staff accounts (Admin / SuperAdmin) cannot place storefront orders."));

        return this.ToActionResult(await _orders.CreateFromCartAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderDto>>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.SuperAdmin))
            return this.ToActionResult(await _orders.GetAllAsync(page, pageSize, cancellationToken));

        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<PagedResult<OrderDto>>.Fail("Unauthorized."));

        return this.ToActionResult(await _orders.GetUserOrdersAsync(_currentUser.UserId, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> Get(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await _orders.GetByIdAsync(id, cancellationToken));

    [HttpGet("number/{orderNumber}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> GetByNumber(
        string orderNumber,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _orders.GetByOrderNumberAsync(orderNumber, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> Cancel(
        Guid id,
        [FromBody] CancelOrderRequest? request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<OrderDetailDto>.Fail("Unauthorized."));

        var isAdmin = _currentUser.IsInRole(Roles.Admin) || _currentUser.IsInRole(Roles.SuperAdmin);
        return this.ToActionResult(await _orders.CancelAsync(
            id, _currentUser.UserId, request?.Reason, isAdmin, cancellationToken));
    }

    [HttpPut("status")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> UpdateStatus(
        [FromBody] OrderStatusUpdateDto dto,
        CancellationToken cancellationToken)
    {
        var changedBy = _currentUser.Email ?? _currentUser.UserId ?? "admin";
        return this.ToActionResult(await _orders.UpdateStatusAsync(dto, changedBy, cancellationToken));
    }

    [HttpGet("{id:guid}/timeline")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderTimelineDto>>>> Timeline(
        Guid id,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _orders.GetTimelineAsync(id, cancellationToken));
}

public class CancelOrderRequest
{
    public string? Reason { get; set; }
}
