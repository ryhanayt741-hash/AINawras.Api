using Identity.Application.Auth.DTOs;
using Identity.Application.Employees.DTOs;
using Identity.Application.Roles.DTOs;
using Identity.Domain.Entities;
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
        var result = await authService.LoginAsync(new LoginRequest("admin", "Admin@12345"), "127.0.0.1");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.False(string.IsNullOrWhiteSpace(result.Value!.AccessToken));
        Assert.Equal("ADMIN", result.Value.RoleCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var authService = new AuthService(db, new JwtTokenGenerator(CreateTestConfig()));
        var result = await authService.LoginAsync(new LoginRequest("admin", "WrongPass!"), "127.0.0.1");

        Assert.False(result.IsSuccess);
        Assert.Equal(401, result.StatusCode);
    }

    [Fact]
    public async Task UpdateRole_SystemRoleDeactivation_IsBlocked()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var adminRole = await db.Roles.FirstAsync(r => r.Code == "ADMIN");
        var roleService = new RoleService(db);

        var result = await roleService.UpdateRoleAsync(
            adminRole.RoleId,
            new UpdateRoleRequest("مدير النظام", false, new List<RolePermissionInput>()),
            1,
            "127.0.0.1"
        );

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task ChangeEmployeeStatus_LastActiveAdmin_CannotBeDeactivated()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var adminEmployee = await db.Employees.Include(e => e.Role).FirstAsync(e => e.Role.Code == "ADMIN");
        var employeeService = new EmployeeService(db);

        var result = await employeeService.ChangeStatusAsync(
            adminEmployee.EmployeeId,
            new ChangeEmployeeStatusRequest(false),
            1,
            "127.0.0.1"
        );

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task DeactivateEmployee_IncrementsTokenVersion_ToRevokeSession()
    {
        using var db = CreateInMemoryDb();
        await IdentityDbSeeder.SeedAsync(db, p => BCrypt.Net.BCrypt.HashPassword(p));

        var staffRole = await db.Roles.FirstAsync(r => r.Code == "STAFF");
        var employeeService = new EmployeeService(db);
        var created = await employeeService.CreateAsync(
            new CreateEmployeeRequest("sara", "Sara@12345", "سارة أحمد", "0999999999", "محاسبة", staffRole.RoleId),
            1,
            "127.0.0.1"
        );

        Assert.True(created.IsSuccess);
        var empId = created.Value!.EmployeeId;

        var statusResult = await employeeService.ChangeStatusAsync(
            empId,
            new ChangeEmployeeStatusRequest(false),
            1,
            "127.0.0.1"
        );

        Assert.True(statusResult.IsSuccess);

        var account = await db.UserAccounts.FirstAsync(a => a.Username == "sara");
        Assert.False(account.IsActive);
        Assert.Equal(2u, account.TokenVersion);
    }
}