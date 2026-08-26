using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Auth;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Constants;
using LuxeWear.Domain.Entities.Identity;
using LuxeWear.Domain.Enums;
using LuxeWear.Infrastructure.Data;
using LuxeWear.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LuxeWear.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly ApplicationDbContext _db;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _db = db;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(dto.Password, dto.ConfirmPassword, StringComparison.Ordinal))
            return Result<AuthResponseDto>.Failure("Password and confirmation do not match.");

        var existing = await _userManager.FindByEmailAsync(dto.Email);
        if (existing is not null)
            return Result<AuthResponseDto>.Failure("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            PhoneNumber = dto.PhoneNumber,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LoyaltyLevel = LoyaltyLevel.Bronze
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
            return Result<AuthResponseDto>.Failure(
                "Registration failed.",
                createResult.Errors.Select(e => e.Description).ToArray());

        await _userManager.AddToRoleAsync(user, Roles.Customer);

        _db.UserProfiles.Add(new UserProfile
        {
            UserId = user.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            DisplayName = $"{dto.FirstName} {dto.LastName}".Trim(),
            WhatsAppNumber = dto.PhoneNumber,
            IsActive = true
        });
        await _db.SaveChangesAsync(cancellationToken);

        return await BuildAuthResponseAsync(user, cancellationToken);
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user is null || !user.IsActive)
            return Result<AuthResponseDto>.Failure("Invalid email or password.");

        if (!await _userManager.CheckPasswordAsync(user, dto.Password))
            return Result<AuthResponseDto>.Failure("Invalid email or password.");

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return await BuildAuthResponseAsync(user, cancellationToken, dto.RememberMe);
    }

    public async Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var validation = await _tokenService.ValidateRefreshTokenAsync(refreshToken, cancellationToken);
        if (!validation.Success || validation.Data.UserId is null)
            return Result<AuthResponseDto>.Failure(validation.Message ?? "Invalid refresh token.");

        var user = await _userManager.FindByIdAsync(validation.Data.UserId);
        if (user is null || !user.IsActive)
            return Result<AuthResponseDto>.Failure("User not found or inactive.");

        return await BuildAuthResponseAsync(user, cancellationToken);
    }

    public async Task<Result> ChangePasswordAsync(string userId, ChangePasswordDto dto, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(dto.NewPassword, dto.ConfirmNewPassword, StringComparison.Ordinal))
            return Result.Failure("New password and confirmation do not match.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
            return Result.Failure("Password change failed.", result.Errors.Select(e => e.Description).ToArray());

        return Result.Ok("Password changed.");
    }

    public async Task<Result> LogoutAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure("User not found.");

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        await _userManager.UpdateAsync(user);
        return Result.Ok("Logged out.");
    }

    private async Task<Result<AuthResponseDto>> BuildAuthResponseAsync(
        ApplicationUser user,
        CancellationToken cancellationToken,
        bool rememberMe = false)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var token = _tokenService.GenerateAccessToken(user.Id, user.Email!, roles, out var expiresAt);
        var refreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(rememberMe ? 30 : 7);
        await _userManager.UpdateAsync(user);

        var profile = await _db.UserProfiles
            .AsNoTracking()
            .Include(p => p.Addresses.Where(a => !a.IsDeleted))
            .FirstOrDefaultAsync(p => p.UserId == user.Id && !p.IsDeleted, cancellationToken);

        var profileDto = profile is null
            ? new UserProfileDto
            {
                UserId = user.Id,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                LoyaltyPoints = user.LoyaltyPoints,
                LoyaltyLevel = user.LoyaltyLevel
            }
            : new UserProfileDto
            {
                UserId = user.Id,
                Email = user.Email!,
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                DisplayName = profile.DisplayName,
                ProfilePictureUrl = profile.ProfilePictureUrl,
                DateOfBirth = profile.DateOfBirth,
                Gender = profile.Gender,
                PhoneNumber = user.PhoneNumber,
                LoyaltyPoints = profile.LoyaltyPoints,
                LoyaltyLevel = profile.LoyaltyLevel,
                PreferredLanguage = profile.PreferredLanguage,
                WhatsAppNumber = profile.WhatsAppNumber,
                Addresses = profile.Addresses.Select(a => new AddressDto
                {
                    Id = a.Id,
                    Label = a.Label,
                    FullName = a.FullName,
                    Phone = a.Phone,
                    AddressLine1 = a.AddressLine1,
                    AddressLine2 = a.AddressLine2,
                    City = a.City,
                    State = a.State,
                    PostalCode = a.PostalCode,
                    Country = a.Country,
                    IsDefault = a.IsDefault
                }).ToList()
            };

        return Result<AuthResponseDto>.Ok(new AuthResponseDto
        {
            Token = token,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            User = profileDto
        });
    }
}
