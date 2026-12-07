using AlNawras.Shared.Common;
using Identity.Application.Roles.DTOs;

namespace Identity.Application.Roles.Services;

public interface IRoleService
{
    Task<Result<List<RoleDto>>> GetAllRolesAsync(CancellationToken ct = default);
    Task<Result<List<PermissionDto>>> GetAllPermissionsAsync(CancellationToken ct = default);
    Task<Result<RoleDto>> CreateRoleAsync(CreateRoleRequest request, uint actorAccountId, string? ip, CancellationToken ct = default);
    Task<Result<RoleDto>> UpdateRoleAsync(uint roleId, UpdateRoleRequest request, uint actorAccountId, string? ip, CancellationToken ct = default);
}