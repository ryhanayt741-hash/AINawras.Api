using AlNawras.Shared.Common;
using Identity.Application.Auth.DTOs;

namespace Identity.Application.Auth.Services;

public interface IAuthService
{
    Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<Result<bool>> LogoutAsync(ulong userId, CancellationToken ct = default);
}