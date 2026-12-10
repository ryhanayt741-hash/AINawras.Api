using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence;

public static class IdentityDbSeeder
{
    public static async Task SeedAsync(IdentityDbContext context, Func<string, string> passwordHasher)
    {
        if (context.Database.IsRelational())
            await context.Database.MigrateAsync();
        else
            await context.Database.EnsureCreatedAsync();

        // 1. إضافة الصلاحيات الأساسية للنظام
        if (!await context.Permissions.AnyAsync())
        {
            var permissions = new List<Permission>
            {
                new() { SectionCode = "ROLES", ActionCode = "VIEW", IsSpecial = false },
                new() { SectionCode = "ROLES", ActionCode = "MANAGE", IsSpecial = false },
                new() { SectionCode = "EMPLOYEES", ActionCode = "VIEW", IsSpecial = false },
                new() { SectionCode = "EMPLOYEES", ActionCode = "CREATE", IsSpecial = false },
                new() { SectionCode = "EMPLOYEES", ActionCode = "EDIT", IsSpecial = false },
                new() { SectionCode = "EMPLOYEES", ActionCode = "DEACTIVATE", IsSpecial = false }
            };
            context.Permissions.AddRange(permissions);
            await context.SaveChangesAsync();
        }

        // 2. إضافة الأدوار النظامية الأساسية (is_system = true)
        if (!await context.Roles.AnyAsync())
        {
            var adminRole = new Role { RoleName = "ADMIN", IsSystem = true };
            var managerRole = new Role { RoleName = "MANAGER", IsSystem = true };
            var staffRole = new Role { RoleName = "STAFF", IsSystem = true };

            context.Roles.AddRange(adminRole, managerRole, staffRole);
            await context.SaveChangesAsync();

            var allPermissions = await context.Permissions.ToListAsync();
            foreach (var perm in allPermissions)
            {
                context.RolePermissions.Add(new RolePermission
                {
                    RoleId = adminRole.RoleId,
                    PermissionId = perm.PermissionId,
                    IsAllowedForRole = true,
                    IsDefaultGranted = true
                });
            }

            await context.SaveChangesAsync();
        }

        // 3. إنشاء حساب Admin افتراضي للدخول الأول
        if (!await context.UserAccounts.AnyAsync(u => u.Username == "admin"))
        {
            var adminRole = await context.Roles.FirstAsync(r => r.RoleName == "ADMIN");
            var adminAccount = new UserAccount
            {
                Username = "admin",
                PasswordHash = passwordHasher("Admin@12345"),
                DisplayName = "مدير النظام الرئيسي",
                AccountKind = "EMPLOYEE",
                IsActive = true,
                TokenVersion = 1
            };
            context.UserAccounts.Add(adminAccount);
            await context.SaveChangesAsync();

            context.Employees.Add(new Employee
            {
                UserId = adminAccount.UserId,
                AccountKind = "EMPLOYEE",
                RoleId = adminRole.RoleId
            });

            await context.SaveChangesAsync();
        }
    }
}