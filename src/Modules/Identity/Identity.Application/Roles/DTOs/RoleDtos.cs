namespace Identity.Application.Roles.DTOs;

public record PermissionDto(uint PermissionId, string Code, string NameAr, string? ModuleName, bool IsAllowedForRole, bool IsDefaultGranted);

public record RoleDto(uint RoleId, string Code, string NameAr, bool IsSystem, bool IsActive, List<PermissionDto> Permissions);

public record CreateRoleRequest(string Code, string NameAr, List<RolePermissionInput> Permissions);

public record UpdateRoleRequest(string NameAr, bool IsActive, List<RolePermissionInput> Permissions);

public record RolePermissionInput(uint PermissionId, bool IsAllowedForRole, bool IsDefaultGranted);