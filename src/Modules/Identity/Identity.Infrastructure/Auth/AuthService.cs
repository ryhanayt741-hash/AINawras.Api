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

    public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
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

        if (!account.IsActive)
            return Result<LoginResponse>.Failure("هذا الحساب معطّل حالياً، يرجى مراجعة الإدارة.", 403);

        // حساب الصلاحيات الفعلية (صلاحيات الدور + الاستثناءات الفردية)
        var effectivePermissions = account.Employee.Role.RolePermissions
            .Where(rp => rp.IsAllowedForRole && rp.IsDefaultGranted)
            .Select(rp => $"{rp.Permission.SectionCode}.{rp.Permission.ActionCode}")
            .ToHashSet();

        foreach (var custom in account.Employee.CustomPermissions)
        {
            var permCode = $"{custom.Permission.SectionCode}.{custom.Permission.ActionCode}";
            if (custom.IsGranted) effectivePermissions.Add(permCode);
            else effectivePermissions.Remove(permCode);
        }

        // تسجيل حدث الدخول في سجل التدقيق history_event
        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "user_account",
            EntityId = account.UserId,
            Action = "Login",
            ActorId = account.UserId,
            Reason = $"تسجيل دخول الموظف: {account.DisplayName}"
        });

        await _db.SaveChangesAsync(ct);

        var (token, expiresAt) = _jwt.Generate(account, account.Employee, effectivePermissions);

        return Result<LoginResponse>.Success(new LoginResponse(
            token,
            expiresAt,
            account.UserId,
            account.DisplayName,
            account.Employee.Role.RoleName,
            effectivePermissions.ToList()
        ));
    }

    public async Task<Result<bool>> LogoutAsync(ulong userId, CancellationToken ct = default)
    {
        var account = await _db.UserAccounts.FirstOrDefaultAsync(a => a.UserId == userId, ct);
        if (account is null)
            return Result<bool>.Failure("الحساب غير موجود.", 404);

        account.TokenVersion += 1;

        _db.HistoryEvents.Add(new HistoryEvent
        {
            EntityType = "user_account",
            EntityId = account.UserId,
            Action = "Update",
            ActorId = account.UserId,
            Reason = "تسجيل خروج الموظف وإبطال الجلسة"
        });

        await _db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }
}