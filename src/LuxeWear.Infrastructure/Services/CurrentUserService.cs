using System.Security.Claims;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace LuxeWear.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string? UserId =>
        User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User?.FindFirstValue(JwtClaimTypes.Sub);

    public string? Email =>
        User?.FindFirstValue(ClaimTypes.Email)
        ?? User?.FindFirstValue(JwtClaimTypes.Email);

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public IEnumerable<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? Enumerable.Empty<string>();

    public bool IsInRole(string role) => User?.IsInRole(role) == true;

    private static class JwtClaimTypes
    {
        public const string Sub = "sub";
        public const string Email = "email";
    }
}
