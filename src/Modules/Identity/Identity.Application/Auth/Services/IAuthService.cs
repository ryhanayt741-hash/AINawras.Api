using AlNawras.Shared.Common;
using Identity.Application.Auth.DTOs;

namespace Identity.Application.Auth.Services;

public interface IAuthService
{
    Task<Result<LoginResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default);
    Task<Result<bool>> LogoutAsync(uint accountId, string? ipAddress, CancellationToken ct = default);
}