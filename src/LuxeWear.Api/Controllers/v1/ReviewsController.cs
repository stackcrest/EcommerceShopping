using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviews;
    private readonly ICurrentUserService _currentUser;

    public ReviewsController(IReviewService reviews, ICurrentUserService currentUser)
    {
        _reviews = reviews;
        _currentUser = currentUser;
    }

    [HttpGet("product/{productId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductReviewDto>>>> ListByProduct(
        Guid productId,
        [FromQuery] bool approvedOnly = true,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _reviews.GetByProductAsync(productId, approvedOnly, cancellationToken));

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<ProductReviewDto>>> Create(
        [FromBody] ReviewCreateDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<ProductReviewDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _reviews.CreateAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpPut("{reviewId:guid}/moderate")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<ProductReviewDto>>> Moderate(
        Guid reviewId,
        [FromBody] ModerateReviewRequest request,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _reviews.ModerateAsync(
            reviewId, request.Approve, request.AdminReply, cancellationToken));
}

public class ModerateReviewRequest
{
    public bool Approve { get; set; }
    public string? AdminReply { get; set; }
}
