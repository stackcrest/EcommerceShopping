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
public class RolesController : Controller
{
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly HashSet<string> ProtectedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        Roles.SuperAdmin, Roles.Admin, Roles.Customer, Roles.Support
    };

    public RolesController(RoleManager<ApplicationRole> roleManager, UserManager<ApplicationUser> userManager)
    {
        _roleManager = roleManager;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in roles)
        {
            if (string.IsNullOrWhiteSpace(role.Name)) continue;
            counts[role.Name] = (await _userManager.GetUsersInRoleAsync(role.Name)).Count;
        }
        ViewBag.UserCounts = counts;
        return View(roles);
    }

    public IActionResult Create() => View(new ApplicationRole());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Role name is required.";
            return View(new ApplicationRole { Description = description });
        }

        if (await _roleManager.RoleExistsAsync(name.Trim()))
        {
            TempData["Error"] = "Role already exists.";
            return View(new ApplicationRole { Name = name, Description = description });
        }

        var result = await _roleManager.CreateAsync(new ApplicationRole(name.Trim()) { Description = description });
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Role created."
            : string.Join("; ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        return View(role);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, string? description)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

        role.Description = description;
        var result = await _roleManager.UpdateAsync(role);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Role updated."
            : string.Join("; ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

        if (ProtectedRoles.Contains(role.Name ?? string.Empty))
        {
            TempData["Error"] = "System roles cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        var users = await _userManager.GetUsersInRoleAsync(role.Name!);
        if (users.Count > 0)
        {
            TempData["Error"] = "Remove users from this role before deleting it.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _roleManager.DeleteAsync(role);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Role deleted."
            : string.Join("; ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Permissions(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

        var claims = await _roleManager.GetClaimsAsync(role);
        var access = claims
            .Where(c => c.Type == AdminMenuSections.ClaimType)
            .ToDictionary(c => c.Value.Split(':')[0], c => AdminMenuSections.Decode(c.Value.Contains(':') ? c.Value.Split(':')[1] : "RW"), StringComparer.OrdinalIgnoreCase);

        ViewBag.Role = role;
        ViewBag.Access = access;
        ViewBag.Sections = AdminMenuSections.All;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(string id, IFormCollection form)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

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

        if (!string.IsNullOrWhiteSpace(role.Name))
        {
            var users = await _userManager.GetUsersInRoleAsync(role.Name);
            foreach (var user in users)
                await _userManager.UpdateSecurityStampAsync(user);
        }

        TempData["Success"] = $"Permissions updated for {role.Name}. Users may need to sign out and back in.";
        return RedirectToAction(nameof(Index));
    }
}
