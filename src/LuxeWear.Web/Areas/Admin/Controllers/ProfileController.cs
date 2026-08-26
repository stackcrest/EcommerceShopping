using System.Security.Claims;
using LuxeWear.Application.DTOs.Auth;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Identity;
using LuxeWear.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = $"{Roles.Admin},{Roles.SuperAdmin}")]
public class ProfileController : Controller
{
    private readonly IUserProfileService _profileService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IFileStorageService _fileStorage;

    public ProfileController(
        IUserProfileService profileService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IFileStorageService fileStorage)
    {
        _profileService = profileService;
        _userManager = userManager;
        _signInManager = signInManager;
        _fileStorage = fileStorage;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _profileService.GetAsync(UserId, cancellationToken);
        var model = result.Data ?? new UserProfileDto
        {
            UserId = UserId,
            FirstName = user.FirstName,
            LastName = user.LastName
        };
        model.Email = user.Email ?? model.Email;
        model.PhoneNumber ??= user.PhoneNumber;
        model.ProfilePictureUrl ??= user.ProfilePictureUrl;
        if (string.IsNullOrWhiteSpace(model.FirstName)) model.FirstName = user.FirstName;
        if (string.IsNullOrWhiteSpace(model.LastName)) model.LastName = user.LastName;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(UserProfileDto model, IFormFile? profileImage, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        model.UserId = UserId;
        model.Email = user.Email ?? model.Email;

        var upload = await ProfilePhotoHelper.TryUploadAsync(profileImage, _fileStorage, model.ProfilePictureUrl, cancellationToken);
        if (!upload.Success)
        {
            TempData["Error"] = upload.Error;
            return RedirectToAction(nameof(Index));
        }

        model.ProfilePictureUrl = upload.Url;
        var result = await _profileService.UpdateAsync(UserId, model, cancellationToken);

        user.FirstName = model.FirstName?.Trim() ?? user.FirstName;
        user.LastName = model.LastName?.Trim() ?? user.LastName;
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.WhatsAppNumber = model.WhatsAppNumber?.Trim();
        user.ProfilePictureUrl = model.ProfilePictureUrl;
        await _userManager.UpdateAsync(user);

        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Profile updated." : result.Message;
        return RedirectToAction(nameof(Index));
    }

    public IActionResult ChangePassword() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword != confirmPassword)
        {
            TempData["Error"] = "New password and confirmation must match.";
            return View();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.Description));
            return View();
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Index));
    }
}
