using AlNawras.Shared.Common;
using AlNawras.Shared.Entities;
using Identity.Application.Roles.DTOs;
using Identity.Application.Roles.Services;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Roles;

public class RoleService : IRoleService
{
    private readonly IdentityDbContext _db;

    public RoleService(IdentityDbContext db) => _db = db;

    public async Task<Result<List<RoleDto>>> GetAllRolesAsync(CancellationToken ct = default)
    {
        var roles = await _db.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .AsNoTracking()
            .ToListAsync(ct);

        var dtos = roles.Select(r => new RoleDto(
            r.RoleId,
            r.Code,
            r.Name,
            r.IsSystem,
            r.IsActive,
            r.RolePermissions.Select(rp => new PermissionDto(
                rp.PermissionId,
                rp.Permission.Code,
                rp.Permission.Name,
                rp.Permission.Name,
                rp.IsAllowedForRole,
                rp.IsDefaultGranted
            )).ToList()
        )).ToList();

        return Result<List<RoleDto>>.Success(dtos);
    }

    public async Task<Result<List<PermissionDto>>> GetAllPermissionsAsync(CancellationToken ct = default)
    {
        var perms = await _db.Permissions.AsNoTracking()
            .Select(p => new PermissionDto(p.PermissionId, p.Code, p.Name, p.Name, true, false))
            .ToListAsync(ct);

        return Result<List<PermissionDto>>.Success(perms);
    }

    public async Task<Result<RoleDto>> CreateRoleAsync(CreateRoleRequest request, uint actorAccountId, string? ip, CancellationToken ct = default)
    {
        var exists = await _db.Roles.AnyAsync(r => r.Code == request.Code.ToUpper(), ct);
        if (exists)
            return Result<RoleDto>.Failure("رمز الدور مستخدم مسبقاً.", 409);

        var role = new Role
        {
            Code = request.Code.Trim().ToUpper(),
            Name = request.NameAr.Trim(),
            IsSystem = false,
            IsActive = true
        };

        foreach (var p in request.Permissions)
        {
            role.RolePermissions.Add(new RolePermission
            {
                PermissionId = p.PermissionId,
                IsAllowedForRole = p.IsAllowedForRole,
                IsDefaultGranted = p.IsDefaultGranted
            });
        }

        _db.Roles.Add(role);
        await _db.SaveChangesAsync(ct);

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "role",
            EntityId = role.RoleId,
            Action = "CREATE",
            ActorId = actorAccountId,
            IpAddress = ip,
            Note = $"إنشاء دور جديد: {role.Name} ({role.Code})"
        });
        await _db.SaveChangesAsync(ct);

        var all = await GetAllRolesAsync(ct);
        return Result<RoleDto>.Success(all.Value!.First(r => r.RoleId == role.RoleId));
    }

    public async Task<Result<RoleDto>> UpdateRoleAsync(uint roleId, UpdateRoleRequest request, uint actorAccountId, string? ip, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.RoleId == roleId, ct);

        if (role is null)
            return Result<RoleDto>.Failure("الدور غير موجود.", 404);

        // حماية الأدوار النظامية (is_system) من التعطيل
        if (role.IsSystem && !request.IsActive)
            return Result<RoleDto>.Failure("لا يمكن تعطيل دور أساسي في النظام.", 400);

        role.Name = request.NameAr.Trim();
        role.IsActive = request.IsActive;

        // تحديث صلاحيات الدور
        _db.RolePermissions.RemoveRange(role.RolePermissions);
        foreach (var p in request.Permissions)
        {
            role.RolePermissions.Add(new RolePermission
            {
                RoleId = role.RoleId,
                PermissionId = p.PermissionId,
                IsAllowedForRole = p.IsAllowedForRole,
                IsDefaultGranted = p.IsDefaultGranted
            });
        }

        // إبطال جلسات جميع الموظفين التابعين لهذا الدور فوراً
        var affectedAccounts = await _db.UserAccounts
            .Where(a => a.Employee != null && a.Employee.RoleId == roleId)
            .ToListAsync(ct);

        foreach (var acc in affectedAccounts)
            acc.TokenVersion += 1;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "role",
            EntityId = role.RoleId,
            Action = "UPDATE",
            ActorId = actorAccountId,
            IpAddress = ip,
            Note = $"تعديل الدور وصلاحياته: {role.Name}"
        });

        await _db.SaveChangesAsync(ct);

        var all = await GetAllRolesAsync(ct);
        return Result<RoleDto>.Success(all.Value!.First(r => r.RoleId == role.RoleId));
    }
}



        


    