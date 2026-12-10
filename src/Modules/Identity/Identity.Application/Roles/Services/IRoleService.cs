using AlNawras.Shared.Common;
using Identity.Application.Roles.DTOs;

namespace Identity.Application.Roles.Services;

public interface IRoleService
{
    Task<Result<List<RoleDto>>> GetAllRolesAsync(CancellationToken ct = default);
    Task<Result<List<PermissionDto>>> GetAllPermissionsAsync(CancellationToken ct = default);
    Task<Result<RoleDto>> CreateRoleAsync(CreateRoleRequest request, ulong actorUserId, CancellationToken ct = default);
    Task<Result<RoleDto>> UpdateRoleAsync(uint roleId, UpdateRoleRequest request, ulong actorUserId, CancellationToken ct = default);
}