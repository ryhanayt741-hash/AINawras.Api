namespace Identity.Domain.Entities;

public class UserAccount
{
    public ulong UserId { get; set; } // PK, UK1 (مطابق لـ BIGINT UNSIGNED)
    public string Username { get; set; } = string.Empty; // UK
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty; // مطابق لـ display_name
    public bool IsActive { get; set; } = true;
    public string AccountKind { get; set; } = "EMPLOYEE"; // UK1, CHK
    public uint TokenVersion { get; set; } = 1; // لإبطال الجلسة فوراً عند التعطيل
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public Employee? Employee { get; set; }
}