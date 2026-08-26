using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.ViewComponents;

public class MegaMenuViewComponent : ViewComponent
{
    private readonly ICategoryService _categoryService;

    public MegaMenuViewComponent(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var tree = await _categoryService.GetTreeAsync();
        return View(tree.Data ?? Array.Empty<CategoryTreeDto>());
    }
}
