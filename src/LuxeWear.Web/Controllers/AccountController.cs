using LuxeWear.Application.DTOs.Auth;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Identity;
using LuxeWear.Web.Helpers;
using LuxeWear.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IUserProfileService _profileService;
    private readonly IFileStorageService _fileStorage;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IUserProfileService profileService,
        IFileStorageService fileStorage)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _profileService = profileService;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (model.Password != model.ConfirmPassword)
            ModelState.AddModelError(nameof(model.ConfirmPassword), "Passwords do not match.");

        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = model.PhoneNumber,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var create = await _userManager.CreateAsync(user, model.Password);
        if (!create.Succeeded)
        {
            foreach (var error in create.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, Roles.Customer);
        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user is not null)
            {
                if (await _userManager.IsInRoleAsync(user, Roles.SuperAdmin))
                    return RedirectToAction("Index", "Dashboard", new { area = "SuperAdmin" });
                if (await _userManager.IsInRoleAsync(user, Roles.Admin))
                    return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Account locked. Try again later.");
        else
            ModelState.AddModelError(string.Empty, "Invalid email or password.");

        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var profile = await _profileService.GetAsync(user.Id, cancellationToken);
        var model = profile.Data ?? new UserProfileDto
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName
        };

        model.Email = user.Email ?? model.Email;
        model.PhoneNumber ??= user.PhoneNumber;
        model.ProfilePictureUrl ??= user.ProfilePictureUrl;
        if (string.IsNullOrWhiteSpace(model.FirstName)) model.FirstName = user.FirstName;
        if (string.IsNullOrWhiteSpace(model.LastName)) model.LastName = user.LastName;
        if (string.IsNullOrWhiteSpace(model.DisplayName))
            model.DisplayName = $"{model.FirstName} {model.LastName}".Trim();

        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(UserProfileDto model, IFormFile? profileImage, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        model.UserId = user.Id;
        model.Email = user.Email ?? model.Email;

        var upload = await ProfilePhotoHelper.TryUploadAsync(profileImage, _fileStorage, model.ProfilePictureUrl, cancellationToken);
        if (!upload.Success)
        {
            TempData["Toast"] = upload.Error;
            return RedirectToAction(nameof(Profile));
        }

        model.ProfilePictureUrl = upload.Url;
        var result = await _profileService.UpdateAsync(user.Id, model, cancellationToken);

        user.FirstName = model.FirstName?.Trim() ?? user.FirstName;
        user.LastName = model.LastName?.Trim() ?? user.LastName;
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.WhatsAppNumber = model.WhatsAppNumber?.Trim();
        user.ProfilePictureUrl = model.ProfilePictureUrl;
        await _userManager.UpdateAsync(user);

        TempData["Toast"] = result.Success ? "Profile updated." : result.Message;
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    public async Task<IActionResult> Addresses(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        var user = await _userManager.GetUserAsync(User);
        var profile = await _profileService.GetAsync(userId, cancellationToken);
        var fullName = $"{profile.Data?.FirstName} {profile.Data?.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = $"{user?.FirstName} {user?.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = user?.Email ?? "";

        ViewBag.DefaultFullName = fullName;
        ViewBag.DefaultPhone = profile.Data?.PhoneNumber
            ?? user?.PhoneNumber
            ?? profile.Data?.WhatsAppNumber
            ?? user?.WhatsAppNumber
            ?? "";

        return View(profile.Data?.Addresses ?? new List<AddressDto>());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Addresses(AddressDto model, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        var user = await _userManager.GetUserAsync(User);
        var profile = await _profileService.GetAsync(userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(model.FullName))
        {
            model.FullName = $"{profile.Data?.FirstName} {profile.Data?.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(model.FullName))
                model.FullName = $"{user?.FirstName} {user?.LastName}".Trim();
            if (string.IsNullOrWhiteSpace(model.FullName))
                model.FullName = user?.Email ?? "";
        }

        if (string.IsNullOrWhiteSpace(model.Phone))
        {
            model.Phone = profile.Data?.PhoneNumber
                ?? user?.PhoneNumber
                ?? profile.Data?.WhatsAppNumber
                ?? user?.WhatsAppNumber
                ?? "";
        }

        var result = model.Id == Guid.Empty
            ? await _profileService.AddAddressAsync(userId, model, cancellationToken)
            : await _profileService.UpdateAddressAsync(userId, model, cancellationToken);

        TempData["Toast"] = result.Success ? "Address saved." : result.Message;
        return RedirectToAction(nameof(Addresses));
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (model.NewPassword != model.ConfirmNewPassword)
            ModelState.AddModelError(nameof(model.ConfirmNewPassword), "Passwords do not match.");

        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Toast"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
