using LuxeWear.Domain.Common;
using LuxeWear.Domain.Entities.Catalog;

namespace LuxeWear.Domain.Entities.Identity;

public class FavouriteBrand : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public Guid BrandId { get; set; }

    public UserProfile? UserProfile { get; set; }
    public Brand? Brand { get; set; }
}
