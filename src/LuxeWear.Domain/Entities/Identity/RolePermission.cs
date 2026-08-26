using LuxeWear.Domain.Common;

namespace LuxeWear.Domain.Entities.Identity;

public class RolePermission : BaseEntity
{
    public string RoleId { get; set; } = string.Empty;
    public Guid PermissionId { get; set; }

    public Permission? Permission { get; set; }
}
