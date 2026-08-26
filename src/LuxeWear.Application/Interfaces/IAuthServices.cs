using LuxeWear.Application.Common;
using LuxeWear.Application.DTOs.Auth;

namespace LuxeWear.Application.Interfaces;

/// <summary>
/// Auth operations. Full ASP.NET Identity implementation lives in Infrastructure;
/// Application defines the contract and any orchestration that does not require Identity types.
/// </summary>
public interface IAuthService
{
    Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken = default);
    Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);
    Task<Result<AuthResponseDto>> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<Result> ChangePasswordAsync(string userId, ChangePasswordDto dto, CancellationToken cancellationToken = default);
    Task<Result> LogoutAsync(string userId, CancellationToken cancellationToken = default);
}

public interface IUserProfileService
{
    Task<Result<UserProfileDto>> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task<Result<UserProfileDto>> UpdateAsync(string userId, UserProfileDto dto, CancellationToken cancellationToken = default);
    Task<Result<AddressDto>> AddAddressAsync(string userId, AddressDto dto, CancellationToken cancellationToken = default);
    Task<Result<AddressDto>> UpdateAddressAsync(string userId, AddressDto dto, CancellationToken cancellationToken = default);
    Task<Result> DeleteAddressAsync(string userId, Guid addressId, CancellationToken cancellationToken = default);
}

public interface ITokenService
{
    string GenerateAccessToken(string userId, string email, IEnumerable<string> roles, out DateTime expiresAt);
    string GenerateRefreshToken();
    Task<Result<(string UserId, string Email)>> ValidateRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
}
