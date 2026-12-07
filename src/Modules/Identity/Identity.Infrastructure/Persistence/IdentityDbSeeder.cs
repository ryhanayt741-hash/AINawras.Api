using Identity.Domain.Entities;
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
                new() { Code = "roles.view", Name = "عرض الأدوار والصلاحيات", Module = "Identity" },
                new() { Code = "roles.manage", Name = "إدارة الأدوار والصلاحيات", Module = "Identity" },
                new() { Code = "employees.view", Name = "عرض الموظفين", Module = "Identity" },
                new() { Code = "employees.create", Name = "إنشاء حساب موظف", Module = "Identity" },
                new() { Code = "employees.edit", Name = "تعديل بيانات وصلاحيات موظف", Module = "Identity" },
                new() { Code = "employees.deactivate", Name = "تعطيل حساب موظف", Module = "Identity" }
            };
            context.Permissions.AddRange(permissions);
            await context.SaveChangesAsync();
        }

        // 2. إضافة الأدوار النظامية الأساسية (is_system = true)
        if (!await context.Roles.AnyAsync())
        {
            var adminRole = new Role { Code = "ADMIN", Name = "مدير النظام (المالك)", IsSystem = true, IsActive = true };
            var managerRole = new Role { Code = "MANAGER", Name = "مدير تشغيل", IsSystem = true, IsActive = true };
            var staffRole = new Role { Code = "STAFF", Name = "موظف", IsSystem = true, IsActive = true };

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
            var adminRole = await context.Roles.FirstAsync(r => r.Code == "ADMIN");
            var adminAccount = new UserAccount
            {
                Username = "admin",
                PasswordHash = passwordHasher("Admin@12345"),
                AccountKind = "EMPLOYEE",
                IsActive = true,
                TokenVersion = 1
            };
            context.UserAccounts.Add(adminAccount);
            await context.SaveChangesAsync();

            context.Employees.Add(new Employee
            {
                AccountId = adminAccount.AccountId,
                AccountKind = "EMPLOYEE",
                RoleId = adminRole.RoleId,
                FullName = "مدير النظام الرئيسي",
                JobTitle = "System Administrator"
            });
            await context.SaveChangesAsync();
        }
    }
}