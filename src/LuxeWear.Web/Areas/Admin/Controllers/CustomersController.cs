using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class CustomersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var customers = await _userManager.GetUsersInRoleAsync(Roles.Customer);
        var query = customers.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                (u.Email != null && u.Email.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (u.UserName != null && u.UserName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                u.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.LastName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        ViewBag.Search = search;
        return View(query.OrderByDescending(u => u.CreatedAt).ToList());
    }

    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "Customer not found.";
            return RedirectToAction(nameof(Index));
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(Roles.Customer))
        {
            TempData["Error"] = "User is not a customer.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.IsLockedOut = await _userManager.IsLockedOutAsync(user);
        ViewBag.Roles = roles;
        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLockout(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "Customer not found.";
            return RedirectToAction(nameof(Index));
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            user.IsActive = true;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = "Customer unlocked.";
        }
        else
        {
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            user.IsActive = false;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = "Customer locked.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
