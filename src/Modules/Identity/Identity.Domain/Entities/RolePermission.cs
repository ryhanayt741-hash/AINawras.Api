namespace Identity.Domain.Entities;

public class RolePermission
{
    public uint RoleId { get; set; }
    public uint PermissionId { get; set; }
    public bool IsAllowedForRole { get; set; } = true;
    public bool IsDefaultGranted { get; set; } = true;

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}