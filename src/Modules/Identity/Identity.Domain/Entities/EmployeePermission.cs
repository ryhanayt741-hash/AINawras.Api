namespace Identity.Domain.Entities;

public class EmployeePermission
{
    public ulong EmployeeId { get; set; } // PK, FK (مطابق لـ BIGINT UNSIGNED)
    public uint PermissionId { get; set; } // PK, FK (مطابق لـ INT UNSIGNED)
    public bool IsGranted { get; set; } // true = منح إضافي، false = سحب صلاحية
    public ulong UpdatedBy { get; set; } // FK, NOT NULL (مطابق لـ BIGINT UNSIGNED)
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public Employee Employee { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}