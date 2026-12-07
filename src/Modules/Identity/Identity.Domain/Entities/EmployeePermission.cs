namespace Identity.Domain.Entities;

public class EmployeePermission
{
    public uint EmployeeId { get; set; }
    public uint PermissionId { get; set; }
    public bool IsGranted { get; set; } // true = منح إضافي، false = سحب صلاحية
    public uint? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Employee Employee { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}