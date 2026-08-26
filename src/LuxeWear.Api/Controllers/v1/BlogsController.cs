using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class BlogsController : ControllerBase
{
    private readonly IBlogService _blogs;

    public BlogsController(IBlogService blogs) => _blogs = blogs;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<BlogPostDto>>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await _blogs.GetPublishedAsync(page, pageSize, cancellationToken));

    [HttpGet("slug/{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<BlogPostDto>>> GetBySlug(
        string slug,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _blogs.GetBySlugAsync(slug, cancellationToken));
}
