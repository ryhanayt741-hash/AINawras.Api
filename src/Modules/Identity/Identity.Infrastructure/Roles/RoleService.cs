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
            r.RoleName,
            r.IsSystem,
            r.RolePermissions.Select(rp => new PermissionDto(
                rp.PermissionId,
                rp.Permission.SectionCode,
                rp.Permission.ActionCode,
                rp.Permission.IsSpecial,
                rp.IsAllowedForRole,
                rp.IsDefaultGranted
            )).ToList()
        )).ToList();

        return Result<List<RoleDto>>.Success(dtos);
    }

    public async Task<Result<List<PermissionDto>>> GetAllPermissionsAsync(CancellationToken ct = default)
    {
        var perms = await _db.Permissions.AsNoTracking()
            .Select(p => new PermissionDto(p.PermissionId, p.SectionCode, p.ActionCode, p.IsSpecial, true, false))
            .ToListAsync(ct);

        return Result<List<PermissionDto>>.Success(perms);
    }

    public async Task<Result<RoleDto>> CreateRoleAsync(CreateRoleRequest request, ulong actorUserId, CancellationToken ct = default)
    {
        var normalizedName = request.RoleName.Trim();
        var exists = await _db.Roles.AnyAsync(r => r.RoleName == normalizedName, ct);
        if (exists)
            return Result<RoleDto>.Failure("اسم الدور مستخدم مسبقاً.", 409);

        var validation = await ValidateRolePermissionsAsync(normalizedName, request.Permissions, ct);
        if (!validation.IsSuccess)
            return Result<RoleDto>.Failure(validation.Error!, validation.StatusCode);

        var role = new Role
        {
            RoleName = normalizedName,
            IsSystem = false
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
            Action = "Create",
            ActorId = actorUserId,
            Reason = $"إنشاء دور جديد: {role.RoleName}"
        });
        await _db.SaveChangesAsync(ct);

        var all = await GetAllRolesAsync(ct);
        return Result<RoleDto>.Success(all.Value!.First(r => r.RoleId == role.RoleId));
    }

    public async Task<Result<RoleDto>> UpdateRoleAsync(uint roleId, UpdateRoleRequest request, ulong actorUserId, CancellationToken ct = default)
    {
        var role = await _db.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.RoleId == roleId, ct);

        if (role is null)
            return Result<RoleDto>.Failure("الدور غير موجود.", 404);

        var normalizedName = request.RoleName.Trim();

        // حماية الأدوار النظامية (is_system) من تغيير اسمها الأساسي
        if (role.IsSystem && !role.RoleName.Equals(normalizedName, StringComparison.OrdinalIgnoreCase))
            return Result<RoleDto>.Failure("لا يمكن تغيير اسم دور أساسي في النظام.", 400);
        var validation = await ValidateRolePermissionsAsync(normalizedName, request.Permissions, ct);
        if (!validation.IsSuccess)
            return Result<RoleDto>.Failure(validation.Error!, validation.StatusCode);

        role.RoleName = normalizedName;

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
            Action = "Update",
            ActorId = actorUserId,
            Reason = $"تعديل الدور وصلاحياته: {role.RoleName}"
        });

        await _db.SaveChangesAsync(ct);

        var all = await GetAllRolesAsync(ct);
        return Result<RoleDto>.Success(all.Value!.First(r => r.RoleId == role.RoleId));
    }

    private async Task<Result<bool>> ValidateRolePermissionsAsync(string roleName, List<RolePermissionInput> inputs, CancellationToken ct)
    {
        var allPermissions = await _db.Permissions.AsNoTracking().ToListAsync(ct);
        var grantedPerms = new List<Permission>();

        foreach (var item in inputs)
        {
            var perm = allPermissions.FirstOrDefault(p => p.PermissionId == item.PermissionId);
            if (perm is null)
                return Result<bool>.Failure($"الصلاحية رقم {item.PermissionId} غير موجودة.", 400);

            if (item.IsDefaultGranted && !item.IsAllowedForRole)
                return Result<bool>.Failure("لا يمكن منح صلاحية افتراضياً وهي غير مسموحة للدور.", 400);

            if (item.IsDefaultGranted)
            {
                // قيود مدير المستودع (Warehouse Manager)
                if (roleName.Equals("WAREHOUSE_MANAGER", StringComparison.OrdinalIgnoreCase) ||
                    roleName.Contains("Warehouse", StringComparison.OrdinalIgnoreCase))
                {
                    if (perm.SectionCode.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) ||
                        perm.SectionCode.Equals("PRICES", StringComparison.OrdinalIgnoreCase) ||
                        (perm.SectionCode.Equals("ORDERS", StringComparison.OrdinalIgnoreCase) &&
                         perm.ActionCode.Equals("CANCEL", StringComparison.OrdinalIgnoreCase)))
                    {
                        return Result<bool>.Failure("لا يمكن منح مدير المستودع صلاحيات الإدارة أو الأسعار أو إلغاء الطلبيات.", 400);
                    }
                }
                grantedPerms.Add(perm);
            }
        }

        // التحقق من قاعدة تبعية العرض (VIEW) لكل قسم
        foreach (var section in grantedPerms.Select(p => p.SectionCode).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var hasOtherAction = grantedPerms.Any(p => p.SectionCode.Equals(section, StringComparison.OrdinalIgnoreCase) &&
                                                       !p.ActionCode.Equals("VIEW", StringComparison.OrdinalIgnoreCase));
            var hasView = grantedPerms.Any(p => p.SectionCode.Equals(section, StringComparison.OrdinalIgnoreCase) &&
                                                p.ActionCode.Equals("VIEW", StringComparison.OrdinalIgnoreCase));
            if (hasOtherAction && !hasView)
                return Result<bool>.Failure($"لا يمكن منح صلاحيات في قسم {section} بدون صلاحية العرض (VIEW).", 400);
        }

        return Result<bool>.Success(true);
    }
}