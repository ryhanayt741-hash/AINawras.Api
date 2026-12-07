namespace Identity.Domain.Entities;

public class UserAccount
{
    public uint AccountId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string AccountKind { get; set; } = "EMPLOYEE"; // EMPLOYEE | TRADER
    public bool IsActive { get; set; } = true;
    public uint TokenVersion { get; set; } = 1; // لإبطال الجلسات فوراً (G-04)
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Employee? Employee { get; set; }
}