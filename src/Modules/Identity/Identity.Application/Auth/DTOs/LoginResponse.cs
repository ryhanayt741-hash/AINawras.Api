namespace Identity.Application.Auth.DTOs;

public record LoginResponse(
    string AccessToken,
    DateTime ExpiresAt,
    uint AccountId,
    uint EmployeeId,
    string FullName,
    string RoleCode,
    List<string> Permissions
);