using Asp.Versioning;
using LuxeWear.Api.Extensions;
using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Auth;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUserProfileService _profileService;
    private readonly ICurrentUserService _currentUser;

    public AuthController(
        IAuthService authService,
        IUserProfileService profileService,
        ICurrentUserService currentUser)
    {
        _authService = authService;
        _profileService = profileService;
        _currentUser = currentUser;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(
        [FromBody] RegisterDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _authService.RegisterAsync(dto, cancellationToken));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(
        [FromBody] LoginDto dto,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _authService.LoginAsync(dto, cancellationToken));

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
        => this.ToActionResult(await _authService.RefreshTokenAsync(request.RefreshToken, cancellationToken));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> Me(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<UserProfileDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _profileService.GetAsync(_currentUser.UserId, cancellationToken));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse>> ChangePassword(
        [FromBody] ChangePasswordDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse.Fail("Unauthorized."));

        return this.ToActionResult(await _authService.ChangePasswordAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponse>> Logout(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse.Fail("Unauthorized."));

        return this.ToActionResult(await _authService.LogoutAsync(_currentUser.UserId, cancellationToken));
    }
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
