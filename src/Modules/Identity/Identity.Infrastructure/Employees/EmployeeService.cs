using AlNawras.Shared.Common;
using AlNawras.Shared.Entities;
using Identity.Application.Employees.DTOs;
using Identity.Application.Employees.Services;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Employees;

public class EmployeeService : IEmployeeService
{
    private readonly IdentityDbContext _db;

    public EmployeeService(IdentityDbContext db) => _db = db;

    public async Task<Result<List<EmployeeDto>>> GetAllAsync(CancellationToken ct = default)
    {
        var employees = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .Include(e => e.CustomPermissions)
                .ThenInclude(ep => ep.Permission)
            .AsNoTracking()
            .ToListAsync(ct);

        var result = employees.Select(MapToDto).ToList();
        return Result<List<EmployeeDto>>.Success(result);
    }

    public async Task<Result<EmployeeDto>> CreateAsync(CreateEmployeeRequest request, ulong actorUserId, CancellationToken ct = default)
    {
        var username = request.Username.Trim().ToLower();
        if (await _db.UserAccounts.AnyAsync(a => a.Username == username, ct))
            return Result<EmployeeDto>.Failure("اسم المستخدم مستخدم مسبقاً.", 409);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == request.RoleId, ct);
        if (role is null)
            return Result<EmployeeDto>.Failure("الدور المحدد غير موجود.", 400);

        var account = new UserAccount
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            DisplayName = request.DisplayName.Trim(),
            AccountKind = "EMPLOYEE",
            IsActive = true,
            TokenVersion = 1
        };

        _db.UserAccounts.Add(account);
        await _db.SaveChangesAsync(ct);

        var employee = new Employee
        {
            UserId = account.UserId,
            AccountKind = "EMPLOYEE",
            RoleId = role.RoleId,
            Phone = request.Phone?.Trim()
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.UserId,
            Action = "Create",
            ActorId = actorUserId,
            Reason = $"إنشاء موظف جديد: {account.DisplayName} بدور {role.RoleName}"
        });
        await _db.SaveChangesAsync(ct);

        var all = await GetAllAsync(ct);
        return Result<EmployeeDto>.Success(all.Value!.First(e => e.UserId == employee.UserId));
    }

    public async Task<Result<EmployeeDto>> UpdateAsync(ulong userId, UpdateEmployeeRequest request, ulong actorUserId, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
            .FirstOrDefaultAsync(e => e.UserId == userId, ct);

        if (employee is null)
            return Result<EmployeeDto>.Failure("الموظف غير موجود.", 404);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == request.RoleId, ct);
        if (role is null)
            return Result<EmployeeDto>.Failure("الدور المحدد غير موجود.", 400);

        // منع سحب دور ADMIN من آخر مدير نشط
        if (employee.Role.RoleName.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) &&
            !role.RoleName.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) &&
            employee.Account.IsActive)
        {
            var activeAdminsCount = await _db.Employees
                .CountAsync(e => e.Role.RoleName == "ADMIN" && e.Account.IsActive, ct);
            if (activeAdminsCount <= 1)
                return Result<EmployeeDto>.Failure("لا يمكن تغيير دور آخر مدير نظام نشط.", 400);
        }
        employee.Account.DisplayName = request.DisplayName.Trim();
        employee.Phone = request.Phone?.Trim();
        employee.RoleId = role.RoleId;
        employee.Account.TokenVersion += 1;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.UserId,
            Action = "Update",
            ActorId = actorUserId,
            Reason = $"تحديث بيانات الموظف: {employee.Account.DisplayName}"
        });

        await _db.SaveChangesAsync(ct);

        var all = await GetAllAsync(ct);
        return Result<EmployeeDto>.Success(all.Value!.First(e => e.UserId == employee.UserId));
    }

    public async Task<Result<EmployeeDto>> UpdatePermissionsAsync(ulong userId, UpdateEmployeePermissionsRequest request, ulong actorUserId, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .Include(e => e.CustomPermissions)
            .FirstOrDefaultAsync(e => e.UserId == userId, ct);

        if (employee is null)
            return Result<EmployeeDto>.Failure("الموظف غير موجود.", 404);

        var allPermissions = await _db.Permissions.ToListAsync(ct);

        // حساب الصلاحيات الناتجة للتحقق من قاعدة View قبل الحفظ
        var resultingCodes = employee.Role.RolePermissions
            .Where(rp => rp.IsAllowedForRole && rp.IsDefaultGranted)
            .Select(rp => $"{rp.Permission.SectionCode}.{rp.Permission.ActionCode}")
            .ToHashSet();

        foreach (var item in request.Permissions)
        {
            var perm = allPermissions.FirstOrDefault(p => p.PermissionId == item.PermissionId);
            if (perm is null)
                return Result<EmployeeDto>.Failure($"الصلاحية رقم {item.PermissionId} غير موجودة.", 400);

            var code = $"{perm.SectionCode}.{perm.ActionCode}";
            if (item.IsGranted) resultingCodes.Add(code);
            else resultingCodes.Remove(code);
        }

        // التحقق من تبعية View لكل قسم
        foreach (var section in resultingCodes.Select(c => c.Split('.')[0]).Distinct())
        {
            var hasOtherAction = resultingCodes.Any(c => c.StartsWith($"{section}.") && !c.EndsWith(".VIEW", StringComparison.OrdinalIgnoreCase));
            var hasView = resultingCodes.Contains($"{section}.VIEW", StringComparer.OrdinalIgnoreCase);
            if (hasOtherAction && !hasView)
                return Result<EmployeeDto>.Failure($"لا يمكن منح صلاحيات في قسم {section} بدون صلاحية العرض (VIEW).", 400);
        }

        _db.EmployeePermissions.RemoveRange(employee.CustomPermissions);
        foreach (var item in request.Permissions)
        {
            _db.EmployeePermissions.Add(new EmployeePermission
            {
                EmployeeId = employee.UserId,
                PermissionId = item.PermissionId,
                IsGranted = item.IsGranted,
                UpdatedBy = actorUserId,
                UpdatedAt = DateTime.UtcNow
            });
        }

        employee.Account.TokenVersion += 1;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.UserId,
            Action = "Update",
            ActorId = actorUserId,
            Reason = $"تحديث الصلاحيات الاستثنائية للموظف: {employee.Account.DisplayName}"
        });

        await _db.SaveChangesAsync(ct);

        var all = await GetAllAsync(ct);
        return Result<EmployeeDto>.Success(all.Value!.First(e => e.UserId == employee.UserId));
    }

    public async Task<Result<bool>> ChangeStatusAsync(ulong userId, ChangeEmployeeStatusRequest request, ulong actorUserId, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
            .FirstOrDefaultAsync(e => e.UserId == userId, ct);
        if (employee is null)
            return Result<bool>.Failure("الموظف غير موجود.", 404);

        // حماية آخر مدير نظام نشط من التعطيل
        if (!request.IsActive && employee.Role.RoleName.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) && employee.Account.IsActive)
        {
            var activeAdminsCount = await _db.Employees
                .CountAsync(e => e.Role.RoleName == "ADMIN" && e.Account.IsActive, ct);
            if (activeAdminsCount <= 1)
                return Result<bool>.Failure("لا يمكن تعطيل آخر مدير نظام نشط.", 400);
        }

        employee.Account.IsActive = request.IsActive;
        employee.Account.TokenVersion += 1;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.UserId,
            Action = "Update",
            ActorId = actorUserId,
            Reason = $"{(request.IsActive ? "تفعيل" : "تعطيل")} حساب الموظف: {employee.Account.DisplayName}"
        });

        await _db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    private static EmployeeDto MapToDto(Employee e)
    {
        var effective = e.Role.RolePermissions
            .Where(rp => rp.IsAllowedForRole && rp.IsDefaultGranted)
            .Select(rp => $"{rp.Permission.SectionCode}.{rp.Permission.ActionCode}")
            .ToHashSet();

        foreach (var custom in e.CustomPermissions)
        {
            var permCode = $"{custom.Permission.SectionCode}.{custom.Permission.ActionCode}";
            if (custom.IsGranted) effective.Add(permCode);
            else effective.Remove(permCode);
        }

        return new EmployeeDto(
            e.UserId,
            e.Account.Username,
            e.Account.DisplayName,
            e.Phone,
            e.RoleId,
            e.Role.RoleName,
            e.Account.IsActive,
            effective.ToList()
        );
    }
}