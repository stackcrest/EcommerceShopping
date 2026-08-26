using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class CmsController : ControllerBase
{
    private readonly ICmsService _cms;
    private readonly IBannerService _banners;

    public CmsController(ICmsService cms, IBannerService banners)
    {
        _cms = cms;
        _banners = banners;
    }

    [HttpGet("homepage")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<HomepageDto>>> Homepage(CancellationToken cancellationToken)
        => this.ToActionResult(await _cms.GetHomepageAsync(cancellationToken));

    [HttpGet("pages/{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CmsPageDto>>> PageBySlug(string slug, CancellationToken cancellationToken)
        => this.ToActionResult(await _cms.GetPageBySlugAsync(slug, cancellationToken));

    [HttpGet("banners")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BannerDto>>>> Banners(CancellationToken cancellationToken)
        => this.ToActionResult(await _banners.GetActiveAsync(cancellationToken));

    [HttpGet("menus")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MenuDto>>>> Menus(CancellationToken cancellationToken)
        => this.ToActionResult(await _cms.GetMenusAsync(cancellationToken: cancellationToken));

    [HttpGet("faqs")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FaqDto>>>> Faqs(CancellationToken cancellationToken)
        => this.ToActionResult(await _cms.GetFaqsAsync(cancellationToken));

    [HttpGet("testimonials")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TestimonialDto>>>> Testimonials(CancellationToken cancellationToken)
        => this.ToActionResult(await _cms.GetTestimonialsAsync(cancellationToken));

    [HttpPost("banners")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<BannerDto>>> CreateBanner(
        [FromBody] BannerDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _banners.CreateAsync(dto, cancellationToken));

    [HttpPut("banners/{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse<BannerDto>>> UpdateBanner(
        Guid id,
        [FromBody] BannerDto dto,
        CancellationToken cancellationToken)
    {
        dto.Id = id;
        return this.ToActionResult(await _banners.UpdateAsync(dto, cancellationToken));
    }

    [HttpDelete("banners/{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
    public async Task<ActionResult<ApiResponse>> DeleteBanner(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await _banners.DeleteAsync(id, cancellationToken));
}
