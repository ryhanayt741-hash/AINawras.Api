using AlNawras.Shared.Common;
using AlNawras.Shared.Entities;
using Identity.Application.Auth.DTOs;
using Identity.Application.Auth.Services;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly IdentityDbContext _db;
    private readonly JwtTokenGenerator _jwt;

    public AuthService(IdentityDbContext db, JwtTokenGenerator jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default)
    {
        var account = await _db.UserAccounts
            .Include(a => a.Employee!)
                .ThenInclude(e => e.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(a => a.Employee!)
                .ThenInclude(e => e.CustomPermissions)
                    .ThenInclude(ep => ep.Permission)
            .FirstOrDefaultAsync(a => a.Username == request.Username && a.AccountKind == "EMPLOYEE", ct);

        if (account is null || account.Employee is null||!BCrypt.Net.BCrypt.Verify(request.Password, account.PasswordHash))
            return Result<LoginResponse>.Failure("اسم المستخدم أو كلمة المرور غير صحيحة.", 401);

        if (!account.IsActive || !account.Employee.Role.IsActive)
            return Result<LoginResponse>.Failure("هذا الحساب معطّل حالياً، يرجى مراجعة الإدارة.", 403);

        // حساب الصلاحيات الفعلية (صلاحيات الدور + الاستثناءات الفردية)
        var effectivePermissions = account.Employee.Role.RolePermissions
            .Where(rp => rp.IsAllowedForRole && rp.IsDefaultGranted)
            .Select(rp => rp.Permission.Code)
            .ToHashSet();

        foreach (var custom in account.Employee.CustomPermissions)
        {
            if (custom.IsGranted) effectivePermissions.Add(custom.Permission.Code);
            else effectivePermissions.Remove(custom.Permission.Code);
        }

        account.LastLoginAt = DateTime.UtcNow;

        // تسجيل حدث الدخول في سجل التدقيق history_event
        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "user_account",
            EntityId = account.AccountId,
            Action = "LOGIN",
            ActorId = account.AccountId,
            IpAddress = ipAddress,
            Note = $"تسجيل دخول الموظف: {account.Employee.FullName}"
        });

        await _db.SaveChangesAsync(ct);

        var (token, expiresAt) = _jwt.Generate(account, account.Employee, effectivePermissions);

        return Result<LoginResponse>.Success(new LoginResponse(
            token,
            expiresAt,
            account.AccountId,
            account.Employee.EmployeeId,
            account.Employee.FullName,
            account.Employee.Role.Code,
            effectivePermissions.ToList()
        ));
    }

    public async Task<Result<bool>> LogoutAsync(uint accountId, string? ipAddress, CancellationToken ct = default)
    {
        var account = await _db.UserAccounts.FirstOrDefaultAsync(a => a.AccountId == accountId, ct);
        if (account is null)
            return Result<bool>.Failure("الحساب غير موجود.", 404);

        account.TokenVersion += 1;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "user_account",
            EntityId = account.AccountId,
            Action = "LOGOUT",
            ActorId = account.AccountId,
            IpAddress = ipAddress,
            Note = "تسجيل خروج الموظف وإبطال الجلسة"
        });

        await _db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }
}