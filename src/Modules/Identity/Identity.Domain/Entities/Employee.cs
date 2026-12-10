namespace Identity.Domain.Entities;

public class Employee
{
    public ulong UserId { get; set; } // PK, FK* (مطابق لـ user_id BIGINT UNSIGNED)
    public string AccountKind { get; set; } = "EMPLOYEE"; // FK*, CHK
    public uint RoleId { get; set; } // FK (مطابق لـ role_id INT UNSIGNED)
    public string? Phone { get; set; }
    public UserAccount Account { get; set; } = null!;
    public Role Role { get; set; } = null!;
    public ICollection<EmployeePermission> CustomPermissions { get; set; } = new List<EmployeePermission>();
}