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
public class BrandsController : ControllerBase
{
    private readonly IBrandService _brands;

    public BrandsController(IBrandService brands) => _brands = brands;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BrandDto>>>> GetAll(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _brands.GetAllAsync(activeOnly, cancellationToken));

    [HttpGet("featured")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BrandDto>>>> GetFeatured(CancellationToken cancellationToken)
        => this.ToActionResult(await _brands.GetFeaturedAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<BrandDto>>> GetById(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await _brands.GetByIdAsync(id, cancellationToken));

    [HttpGet("slug/{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<BrandDto>>> GetBySlug(string slug, CancellationToken cancellationToken)
        => this.ToActionResult(await _brands.GetBySlugAsync(slug, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<BrandDto>>> Create(
        [FromBody] BrandDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _brands.CreateAsync(dto, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<BrandDto>>> Update(
        Guid id,
        [FromBody] BrandDto dto,
        CancellationToken cancellationToken)
    {
        dto.Id = id;
        return this.ToActionResult(await _brands.UpdateAsync(dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse>> Delete(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await _brands.DeleteAsync(id, cancellationToken));
}
