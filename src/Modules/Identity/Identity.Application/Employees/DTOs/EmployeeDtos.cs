namespace Identity.Application.Employees.DTOs;

public record EmployeeDto(
    ulong UserId,
    string Username,
    string DisplayName,
    string? Phone,
    uint RoleId,
    string RoleName,
    bool IsActive,
    List<string> EffectivePermissions
);

public record CreateEmployeeRequest(
    string Username,
    string Password,
    string DisplayName,
    string? Phone,
    uint RoleId
);

public record UpdateEmployeeRequest(
    string DisplayName,
    string? Phone,
    uint RoleId
);

public record CustomPermissionInput(uint PermissionId, bool IsGranted);

public record UpdateEmployeePermissionsRequest(List<CustomPermissionInput> Permissions);

public record ChangeEmployeeStatusRequest(bool IsActive);