using LuxeWear.Domain.Common;
using LuxeWear.Domain.Enums;

namespace LuxeWear.Domain.Entities.Identity;

public class UserProfile : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public int LoyaltyPoints { get; set; }
    public LoyaltyLevel LoyaltyLevel { get; set; } = LoyaltyLevel.Bronze;
    public string PreferredLanguage { get; set; } = "en";
    public string? WhatsAppNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    public ICollection<UserAddress> Addresses { get; set; } = new List<UserAddress>();
    public ICollection<FavouriteBrand> FavouriteBrands { get; set; } = new List<FavouriteBrand>();
}
