namespace Identity.Domain.Entities;

public class Role
{
    public uint RoleId { get; set; }
    public string Code { get; set; } = string.Empty; // ADMIN, MANAGER, EMPLOYEE...
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystem { get; set; } = false; // لمنع حذف/تعديل الأدوار الأساسية
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}