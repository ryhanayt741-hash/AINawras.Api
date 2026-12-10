namespace Identity.Domain.Entities;

public class Role
{
    public uint RoleId { get; set; } // PK
    public string RoleName { get; set; } = string.Empty; // UK
    public bool IsSystem { get; set; } // يحمي الأدوار الأساسية من الحذف

    // Navigation Properties
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}