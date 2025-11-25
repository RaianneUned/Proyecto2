using System;

namespace Proyecto2.Models;

public class RolePermission
{
    public Guid RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public int PermissionId { get; set; }

    public Permission Permission { get; set; } = null!;
}
