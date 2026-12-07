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

    public async Task<Result<EmployeeDto>> CreateAsync(CreateEmployeeRequest request, uint actorAccountId, string? ip, CancellationToken ct = default)
    {
        var username = request.Username.Trim().ToLower();
        if (await _db.UserAccounts.AnyAsync(a => a.Username == username, ct))
            return Result<EmployeeDto>.Failure("اسم المستخدم مستخدم مسبقاً.", 409);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == request.RoleId && r.IsActive, ct);
        if (role is null)
            return Result<EmployeeDto>.Failure("الدور المحدد غير موجود أو معطّل.", 400);

        var account = new UserAccount
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            AccountKind = "EMPLOYEE",
            IsActive = true,
            TokenVersion = 1
        };

        _db.UserAccounts.Add(account);
        await _db.SaveChangesAsync(ct);

        var employee = new Employee
        {
            AccountId = account.AccountId,
            AccountKind = "EMPLOYEE",
            RoleId = role.RoleId,
            FullName = request.FullName.Trim(),
            Phone = request.Phone?.Trim(),
            JobTitle = request.JobTitle?.Trim()
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.EmployeeId,
            Action = "CREATE",
            ActorId = actorAccountId,
            IpAddress = ip,
            Note = $"إنشاء موظف جديد: {employee.FullName} بدور {role.Name}"
        });
        await _db.SaveChangesAsync(ct);

        var all = await GetAllAsync(ct);
        return Result<EmployeeDto>.Success(all.Value!.First(e => e.EmployeeId == employee.EmployeeId));
    }

    public async Task<Result<EmployeeDto>> UpdateAsync(uint employeeId, UpdateEmployeeRequest request, uint actorAccountId, string? ip, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId, ct);

        if (employee is null)
            return Result<EmployeeDto>.Failure("الموظف غير موجود.", 404);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == request.RoleId && r.IsActive, ct);
        if (role is null)
            return Result<EmployeeDto>.Failure("الدور المحدد غير موجود أو معطّل.", 400);

        // منع سحب دور ADMIN من آخر مدير نشط
        if (employee.Role.Code == "ADMIN" && role.Code != "ADMIN" && employee.Account.IsActive)
        {
            var activeAdminsCount = await _db.Employees
                .CountAsync(e => e.Role.Code == "ADMIN" && e.Account.IsActive, ct);
            if (activeAdminsCount <= 1)
                return Result<EmployeeDto>.Failure("لا يمكن تغيير دور آخر مدير نظام نشط.", 400);
        }
        employee.FullName = request.FullName.Trim();
        employee.Phone = request.Phone?.Trim();
        employee.JobTitle = request.JobTitle?.Trim();
        employee.RoleId = role.RoleId;
        employee.Account.TokenVersion += 1;
        employee.Account.UpdatedAt = DateTime.UtcNow;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.EmployeeId,
            Action = "UPDATE",
            ActorId = actorAccountId,
            IpAddress = ip,
            Note = $"تحديث بيانات الموظف: {employee.FullName}"
        });

        await _db.SaveChangesAsync(ct);

        var all = await GetAllAsync(ct);
        return Result<EmployeeDto>.Success(all.Value!.First(e => e.EmployeeId == employee.EmployeeId));
    }

    public async Task<Result<EmployeeDto>> UpdatePermissionsAsync(uint employeeId, UpdateEmployeePermissionsRequest request, uint actorAccountId, string? ip, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
                .ThenInclude(r => r.RolePermissions)
            .Include(e => e.CustomPermissions)
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId, ct);

        if (employee is null)
            return Result<EmployeeDto>.Failure("الموظف غير موجود.", 404);

        var allowedPermissionIds = employee.Role.RolePermissions
            .Where(rp => rp.IsAllowedForRole)
            .Select(rp => rp.PermissionId)
            .ToHashSet();

        foreach (var item in request.Permissions)
        {
            if (item.IsGranted && !allowedPermissionIds.Contains(item.PermissionId))
                return Result<EmployeeDto>.Failure($"لا يمكن منح صلاحية غير مسموحة لدور الموظف ({employee.Role.Name}).", 400);
        }

        _db.EmployeePermissions.RemoveRange(employee.CustomPermissions);
        foreach (var item in request.Permissions)
        {
            employee.CustomPermissions.Add(new EmployeePermission
            {
                EmployeeId = employee.EmployeeId,
                PermissionId = item.PermissionId,
                IsGranted = item.IsGranted,
                UpdatedBy = actorAccountId,
                UpdatedAt = DateTime.UtcNow
            });
        }

        employee.Account.TokenVersion += 1;
        employee.Account.UpdatedAt = DateTime.UtcNow;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.EmployeeId,
            Action = "UPDATE_PERMISSIONS",
            ActorId = actorAccountId,
            IpAddress = ip,
            Note = $"تخصيص صلاحيات الموظف: {employee.FullName}"
        });

        await _db.SaveChangesAsync(ct);

        var all = await GetAllAsync(ct);
        return Result<EmployeeDto>.Success(all.Value!.First(e => e.EmployeeId == employee.EmployeeId));
    }

    public async Task<Result<bool>> ChangeStatusAsync(uint employeeId, ChangeEmployeeStatusRequest request, uint actorAccountId, string? ip, CancellationToken ct = default)
    {
        var employee = await _db.Employees
            .Include(e => e.Account)
            .Include(e => e.Role)
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId, ct);

        if (employee is null)
            return Result<bool>.Failure("الموظف غير موجود.", 404);

        // حماية آخر مدير نظام نشط من التعطيل
        if (!request.IsActive && employee.Role.Code == "ADMIN" && employee.Account.IsActive)
        {
            var activeAdminsCount = await _db.Employees
                .CountAsync(e => e.Role.Code == "ADMIN" && e.Account.IsActive, ct);
            if (activeAdminsCount <= 1)
                return Result<bool>.Failure("لا يمكن تعطيل آخر مدير نظام نشط.", 400);
        }

        employee.Account.IsActive = request.IsActive;
        employee.Account.TokenVersion += 1;
        employee.Account.UpdatedAt = DateTime.UtcNow;
           _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "employee",
            EntityId = employee.EmployeeId,
            Action = request.IsActive ? "ACTIVATE" : "DEACTIVATE",
            ActorId = actorAccountId,
            IpAddress = ip,
            Note = $"{(request.IsActive ? "تفعيل" : "تعطيل")} حساب الموظف: {employee.FullName}"
        });

        await _db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    private static EmployeeDto MapToDto(Employee e)
    {
        var effective = e.Role.RolePermissions
            .Where(rp => rp.IsAllowedForRole && rp.IsDefaultGranted)
            .Select(rp => rp.Permission.Code)
            .ToHashSet();

        foreach (var custom in e.CustomPermissions)
        {
            if (custom.IsGranted) effective.Add(custom.Permission.Code);
            else effective.Remove(custom.Permission.Code);
        }

        return new EmployeeDto(
            e.EmployeeId,
            e.AccountId,
            e.Account.Username,
            e.FullName,
            e.Phone,
            e.JobTitle,
            e.RoleId,
            e.Role.Code,
            e.Role.Name,
            e.Account.IsActive,
            e.HiredAt,
            effective.ToList()
        );
    }
}
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
  