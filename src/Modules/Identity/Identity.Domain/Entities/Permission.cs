namespace Identity.Domain.Entities;

public class Permission
{
    public uint PermissionId { get; set; } // PK
    public string SectionCode { get; set; } = string.Empty; // UK1
    public string ActionCode { get; set; } = string.Empty; // UK1
    public bool IsSpecial { get; set; } // صلاحية خاصة/استثنائية

    // Navigation Properties
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    public ICollection<EmployeePermission> EmployeePermissions { get; set; } = new List<EmployeePermission>();
}