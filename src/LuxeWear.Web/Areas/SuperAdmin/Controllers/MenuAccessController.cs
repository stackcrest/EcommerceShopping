using System.Security.Claims;
using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class MenuAccessController : Controller
{
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public MenuAccessController(
        RoleManager<ApplicationRole> roleManager,
        UserManager<ApplicationUser> userManager)
    {
        _roleManager = roleManager;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? role = null)
    {
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        var selected = role;
        if (string.IsNullOrWhiteSpace(selected))
            selected = roles.FirstOrDefault(r => r.Name == Roles.Admin)?.Name ?? roles.FirstOrDefault()?.Name;

        var access = new Dictionary<string, (bool CanRead, bool CanWrite)>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            var roleEntity = await _roleManager.FindByNameAsync(selected);
            if (roleEntity != null)
            {
                var claims = await _roleManager.GetClaimsAsync(roleEntity);
                foreach (var claim in claims.Where(c => c.Type == AdminMenuSections.ClaimType))
                {
                    var parts = claim.Value.Split(':', 2);
                    var key = parts[0];
                    var flags = parts.Length > 1 ? parts[1] : "RW";
                    access[key] = AdminMenuSections.Decode(flags);
                }
            }
        }

        ViewBag.Roles = roles;
        ViewBag.SelectedRole = selected;
        ViewBag.Access = access;
        ViewBag.Sections = AdminMenuSections.All;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string roleName, IFormCollection form)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            TempData["Error"] = "Select a role.";
            return RedirectToAction(nameof(Index));
        }

        if (string.Equals(roleName, Roles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "SuperAdmin always has full access and cannot be restricted.";
            return RedirectToAction(nameof(Index), new { role = roleName });
        }

        var role = await _roleManager.FindByNameAsync(roleName);
        if (role is null)
        {
            TempData["Error"] = "Role not found.";
            return RedirectToAction(nameof(Index));
        }

        var existing = (await _roleManager.GetClaimsAsync(role))
            .Where(c => c.Type == AdminMenuSections.ClaimType)
            .ToList();
        foreach (var claim in existing)
            await _roleManager.RemoveClaimAsync(role, claim);

        foreach (var section in AdminMenuSections.All)
        {
            var canRead = form.ContainsKey($"read_{section.Key}");
            var canWrite = form.ContainsKey($"write_{section.Key}");
            if (!canRead && !canWrite) continue;
            var encoded = AdminMenuSections.Encode(canRead, canWrite || canRead);
            await _roleManager.AddClaimAsync(role, new Claim(AdminMenuSections.ClaimType, $"{section.Key}:{encoded}"));
        }

        // Force users in this role to refresh their auth cookie so new claims apply.
        var users = await _userManager.GetUsersInRoleAsync(roleName);
        foreach (var user in users)
            await _userManager.UpdateSecurityStampAsync(user);

        TempData["Success"] =
            $"Menu access saved for {roleName}. Affected users must sign out and sign back in (or refresh after ~30 minutes) to see the new menu.";
        return RedirectToAction(nameof(Index), new { role = roleName });
    }
}
