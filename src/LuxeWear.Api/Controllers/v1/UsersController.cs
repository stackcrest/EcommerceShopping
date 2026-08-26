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
[Authorize]
[Route("api/v{version:apiVersion}/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserProfileService _profiles;
    private readonly ICurrentUserService _currentUser;

    public UsersController(IUserProfileService profiles, ICurrentUserService currentUser)
    {
        _profiles = profiles;
        _currentUser = currentUser;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetProfile(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<UserProfileDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _profiles.GetAsync(_currentUser.UserId, cancellationToken));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> UpdateProfile(
        [FromBody] UserProfileDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<UserProfileDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _profiles.UpdateAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpPost("addresses")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> AddAddress(
        [FromBody] AddressDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<AddressDto>.Fail("Unauthorized."));

        return this.ToActionResult(await _profiles.AddAddressAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpPut("addresses/{id:guid}")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> UpdateAddress(
        Guid id,
        [FromBody] AddressDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse<AddressDto>.Fail("Unauthorized."));

        dto.Id = id;
        return this.ToActionResult(await _profiles.UpdateAddressAsync(_currentUser.UserId, dto, cancellationToken));
    }

    [HttpDelete("addresses/{id:guid}")]
    public async Task<ActionResult<ApiResponse>> DeleteAddress(Guid id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_currentUser.UserId))
            return Unauthorized(ApiResponse.Fail("Unauthorized."));

        return this.ToActionResult(await _profiles.DeleteAddressAsync(_currentUser.UserId, id, cancellationToken));
    }
}
