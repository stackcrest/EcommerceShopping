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
public class ProductsController : ControllerBase
{
    private readonly IProductService _products;

    public ProductsController(IProductService products) => _products = products;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetList(
        [FromQuery] ProductFilterDto filter,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _products.GetFilteredAsync(filter, cancellationToken));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _products.GetByIdAsync(id, cancellationToken));

    [HttpGet("slug/{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetBySlug(
        string slug,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _products.GetBySlugAsync(slug, cancellationToken));

    [HttpGet("{id:guid}/related")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductListDto>>>> GetRelated(
        Guid id,
        [FromQuery] int take = 8,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _products.GetRelatedAsync(id, take, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Create(
        [FromBody] ProductCreateDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _products.CreateAsync(dto, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Update(
        Guid id,
        [FromBody] ProductUpdateDto dto,
        CancellationToken cancellationToken)
    {
        dto.Id = id;
        return this.ToActionResult(await _products.UpdateAsync(dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse>> Delete(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await _products.DeleteAsync(id, cancellationToken));
}
