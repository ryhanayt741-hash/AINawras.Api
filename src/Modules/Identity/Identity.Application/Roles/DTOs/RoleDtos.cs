namespace Identity.Application.Roles.DTOs;

public record PermissionDto(
    uint PermissionId,
    string SectionCode,
    string ActionCode,
    bool IsSpecial,
    bool IsAllowedForRole,
    bool IsDefaultGranted
);

public record RoleDto(
    uint RoleId,
    string RoleName,
    bool IsSystem,
    List<PermissionDto> Permissions
);

public record CreateRoleRequest(
    string RoleName,
    List<RolePermissionInput> Permissions
);

public record UpdateRoleRequest(
    string RoleName,
    List<RolePermissionInput> Permissions
);

public record RolePermissionInput(
    uint PermissionId,
    bool IsAllowedForRole,
    bool IsDefaultGranted
);