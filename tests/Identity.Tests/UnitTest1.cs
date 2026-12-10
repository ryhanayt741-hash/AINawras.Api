using Identity.Application.Auth.DTOs;
using Identity.Application.Employees.DTOs;
using Identity.Application.Roles.DTOs;
using Identity.Infrastructure.Auth;
using Identity.Infrastructure.Employees;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Identity.Tests;

public class IdentityModuleTests
{
    private static IdentityDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new IdentityDbContext(options);
    }

    private static IConfiguration CreateTestConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "Test_Secret_Key_For_AlNawras_Identity_Module_2026!",
                ["Jwt:Issuer"] = "AlNawras.Test",
                ["Jwt:Audience"] = "AlNawras.Test",
                ["Jwt:ExpiryMinutes"] = "60"
            })
            .Build();

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAndPermissions()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var authService = new AuthService(db, new JwtTokenGenerator(CreateTestConfig()));
        var result = await authService.LoginAsync(new LoginRequest("admin", "Admin@12345"));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.False(string.IsNullOrWhiteSpace(result.Value!.AccessToken));
        Assert.Equal("ADMIN", result.Value.RoleName);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var authService = new AuthService(db, new JwtTokenGenerator(CreateTestConfig()));
        var result = await authService.LoginAsync(new LoginRequest("admin", "WrongPass!"));

        Assert.False(result.IsSuccess);
        Assert.Equal(401, result.StatusCode);
    }

    [Fact]
    public async Task UpdateRole_SystemRoleRename_IsBlocked()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var adminRole = await db.Roles.FirstAsync(r => r.RoleName == "ADMIN");
        var roleService = new RoleService(db);

        var result = await roleService.UpdateRoleAsync(
            adminRole.RoleId,
            new UpdateRoleRequest("مدير النظام", new List<RolePermissionInput>()),
            1
        );

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task ChangeEmployeeStatus_LastActiveAdmin_CannotBeDeactivated()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var adminEmployee = await db.Employees.Include(e => e.Role).FirstAsync(e => e.Role.RoleName == "ADMIN");
        var employeeService = new EmployeeService(db);

        var result = await employeeService.ChangeStatusAsync(
            adminEmployee.UserId,
            new ChangeEmployeeStatusRequest(false),
            1
        );

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task DeactivateEmployee_IncrementsTokenVersion_ToRevokeSession()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var staffRole = await db.Roles.FirstAsync(r => r.RoleName == "STAFF");
        var employeeService = new EmployeeService(db);
        var created = await employeeService.CreateAsync(
            new CreateEmployeeRequest("sara", "Sara@12345", "سارة أحمد", "0999999999", staffRole.RoleId),
            1
        );
        Assert.True(created.IsSuccess);
        var userId = created.Value!.UserId;

        var statusResult = await employeeService.ChangeStatusAsync(
            userId,
            new ChangeEmployeeStatusRequest(false),
            1
        );

        Assert.True(statusResult.IsSuccess);

        var account = await db.UserAccounts.FirstAsync(a => a.Username == "sara");
        Assert.False(account.IsActive);
        Assert.Equal(2u, account.TokenVersion);
    }
}