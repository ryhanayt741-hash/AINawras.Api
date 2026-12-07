namespace Identity.Domain.Entities;

public class Permission
{
    public uint PermissionId { get; set; }
    public string Code { get; set; } = string.Empty; // مثل: employees.create, roles.manage
    public string Name { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty; // Identity, Orders, Inventory, Catalog
    public string? Description { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    public ICollection<EmployeePermission> EmployeePermissions { get; set; } = new List<EmployeePermission>();
}