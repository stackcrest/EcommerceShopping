using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
[Authorize(Policy = MenuAccessPolicies.Prefix + AdminMenuSections.SaBlog)]
public class BlogController : Controller
{
    private readonly IBlogService _blogService;

    public BlogController(IBlogService blogService) => _blogService = blogService;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _blogService.GetAllAsync(cancellationToken);
        return View(result.Data ?? Array.Empty<BlogPostDto>());
    }

    public IActionResult Create() => View(new BlogPostDto { IsPublished = true, AuthorName = "LuxeWear Editor" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BlogPostDto model, CancellationToken cancellationToken)
    {
        var result = await _blogService.CreateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }
        TempData["Success"] = "Post created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var result = await _blogService.GetByIdAsync(id, cancellationToken);
        if (!result.Success || result.Data is null)
            return NotFound();
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(BlogPostDto model, CancellationToken cancellationToken)
    {
        var result = await _blogService.UpdateAsync(model, cancellationToken);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(model);
        }
        TempData["Success"] = "Post updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _blogService.DeleteAsync(id, cancellationToken);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Post deleted." : result.Message;
        return RedirectToAction(nameof(Index));
    }
}
