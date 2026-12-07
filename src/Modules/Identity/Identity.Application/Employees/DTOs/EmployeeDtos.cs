namespace Identity.Application.Employees.DTOs;

public record EmployeeDto(
    uint EmployeeId,
    uint AccountId,
    string Username,
    string FullName,
    string? Phone,
    string? JobTitle,
    uint RoleId,
    string RoleCode,
    string RoleName,
    bool IsActive,
    DateTime HiredAt,
    List<string> EffectivePermissions
);

public record CreateEmployeeRequest(
    string Username,
    string Password,
    string FullName,
    string? Phone,
    string? JobTitle,
    uint RoleId
);

public record UpdateEmployeeRequest(
    string FullName,
    string? Phone,
    string? JobTitle,
    uint RoleId
);

public record CustomPermissionInput(uint PermissionId, bool IsGranted);

public record UpdateEmployeePermissionsRequest(List<CustomPermissionInput> Permissions);

public record ChangeEmployeeStatusRequest(bool IsActive);