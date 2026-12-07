
using System.Text;
using Identity.Application.Auth.Services;
using Identity.Application.Roles.Services;
using Identity.Infrastructure.Auth;
using AlNawras.Api.Data;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Identity.Infrastructure.Roles;
using Identity.Application.Employees.Services;
using Identity.Infrastructure.Employees;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext <IdentityDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));


// تسجيل خدمات المصادقة و JWT
builder.Services.AddScoped<JwtTokenGenerator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRoleService,RoleService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

// إعداد JWT وفحص إبطال الجلسة الفوري (token_version)
var jwtSecret = builder.Configuration["Jwt:SecretKey"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };

        // التحقق الفوري من token_version ونشاط الحساب في كل طلب
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<IdentityDbContext>();
                var accountIdStr = context.Principal?.FindFirst("account_id")?.Value;
                var tokenVersionStr = context.Principal?.FindFirst("token_version")?.Value;

                if (!uint.TryParse(accountIdStr, out var accountId) || !uint.TryParse(tokenVersionStr, out var tokenVersion))
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var account = await db.UserAccounts.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.AccountId == accountId);

                if (account is null || !account.IsActive || account.TokenVersion != tokenVersion)
                {
                    {
                        context.Fail("Session revoked or account disabled.");
                    }



                }







            }
        };
    });

        builder.Services.AddAuthorization();

        builder.Services.AddHealthChecks();
        var app = builder.Build();

        // تشغيل البيانات الأولية تلقائياً (الأدوار + الصلاحيات + حساب admin)
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await IdentityDbSeeder.SeedAsync(db, password => BCrypt.Net.BCrypt.HashPassword(password));
        }


        app.MapHealthChecks("/health");
        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
            app.MapOpenApi();
        }


        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        app.Run();
    
