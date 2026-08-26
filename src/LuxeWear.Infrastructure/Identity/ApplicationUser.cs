using LuxeWear.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace LuxeWear.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public int LoyaltyPoints { get; set; }
    public LoyaltyLevel LoyaltyLevel { get; set; } = LoyaltyLevel.Bronze;
    public string? WhatsAppNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }
}
