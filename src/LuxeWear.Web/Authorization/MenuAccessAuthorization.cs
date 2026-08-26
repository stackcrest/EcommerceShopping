using System.Security.Claims;
using LuxeWear.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace LuxeWear.Web.Authorization;

public static class MenuAccessPolicies
{
    public const string Prefix = "MenuSection:";

    public static string For(string sectionKey) => Prefix + sectionKey;

    public static void AddMenuAccessAuthorization(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, MenuAccessAuthorizationHandler>();
        services.AddAuthorization(options =>
        {
            foreach (var section in AdminMenuSections.All)
            {
                var key = section.Key;
                options.AddPolicy(For(key), policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.Requirements.Add(new MenuAccessRequirement(key));
                });
            }
        });
    }
}

public sealed class MenuAccessRequirement : IAuthorizationRequirement
{
    public MenuAccessRequirement(string sectionKey) => SectionKey = sectionKey;
    public string SectionKey { get; }
}

public sealed class MenuAccessAuthorizationHandler : AuthorizationHandler<MenuAccessRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MenuAccessRequirement requirement)
    {
        if (context.User.CanAccessMenu(requirement.SectionKey))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

public static class MenuAccessExtensions
{
    /// <summary>
    /// SuperAdmin always has access. Other roles need a MenuAccess claim with Read (R).
    /// </summary>
    public static bool CanAccessMenu(this ClaimsPrincipal? user, string sectionKey)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (user.IsInRole(Roles.SuperAdmin))
            return true;

        if (string.IsNullOrWhiteSpace(sectionKey))
            return false;

        foreach (var claim in user.FindAll(AdminMenuSections.ClaimType))
        {
            var value = claim.Value ?? string.Empty;
            var parts = value.Split(':', 2);
            if (!string.Equals(parts[0], sectionKey, StringComparison.OrdinalIgnoreCase))
                continue;

            var flags = parts.Length > 1 ? parts[1] : "RW";
            var (canRead, canWrite) = AdminMenuSections.Decode(flags);
            if (canRead || canWrite)
                return true;
        }

        return false;
    }

    public static bool CanWriteMenu(this ClaimsPrincipal? user, string sectionKey)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (user.IsInRole(Roles.SuperAdmin))
            return true;

        foreach (var claim in user.FindAll(AdminMenuSections.ClaimType))
        {
            var value = claim.Value ?? string.Empty;
            var parts = value.Split(':', 2);
            if (!string.Equals(parts[0], sectionKey, StringComparison.OrdinalIgnoreCase))
                continue;

            var flags = parts.Length > 1 ? parts[1] : "RW";
            return AdminMenuSections.Decode(flags).CanWrite;
        }

        return false;
    }
}
