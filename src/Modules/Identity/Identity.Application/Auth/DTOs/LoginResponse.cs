namespace Identity.Application.Auth.DTOs;

public record LoginResponse(
    string AccessToken,
    DateTime ExpiresAt,
    ulong UserId,
    string DisplayName,
    string RoleName,
    List<string> Permissions
);