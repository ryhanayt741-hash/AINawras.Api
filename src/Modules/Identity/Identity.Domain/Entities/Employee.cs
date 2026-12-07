namespace Identity.Domain.Entities;

public class Employee
{
    public uint EmployeeId { get; set; }
    public uint AccountId { get; set; }
    public string AccountKind { get; set; } = "EMPLOYEE"; // للـ Composite FK
    public uint RoleId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? JobTitle { get; set; }
    public DateTime HiredAt { get; set; } = DateTime.UtcNow;

    public UserAccount Account { get; set; } = null!;
    public Role Role { get; set; } = null!;
    public ICollection<EmployeePermission> CustomPermissions { get; set; } = new List<EmployeePermission>();
}