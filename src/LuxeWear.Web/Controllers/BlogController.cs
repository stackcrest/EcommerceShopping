using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class BlogController : Controller
{
    private readonly IBlogService _blogService;

    public BlogController(IBlogService blogService)
    {
        _blogService = blogService;
    }

    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
    {
        var result = await _blogService.GetPublishedAsync(page, 9, cancellationToken);
        return View(result.Data);
    }

    public async Task<IActionResult> Details(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return NotFound();

        var result = await _blogService.GetBySlugAsync(slug, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();

        return View(result.Data);
    }
}
