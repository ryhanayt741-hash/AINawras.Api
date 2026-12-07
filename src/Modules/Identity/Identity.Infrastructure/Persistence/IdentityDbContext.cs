using AlNawras.Shared.Entities;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;


namespace Identity.Infrastructure.Persistence;

public class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions options) : base(options) { }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<EmployeePermission> EmployeePermissions => Set<EmployeePermission>();
    public DbSet<HistoryEvent> HistoryEvents => Set<HistoryEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. user_account
        modelBuilder.Entity<UserAccount>(e =>
        {
            e.ToTable("user_account");
            e.HasKey(x => x.AccountId);
            e.Property(x => x.AccountId).HasColumnName("account_id").ValueGeneratedOnAdd();
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.AccountKind).HasColumnName("account_kind").HasMaxLength(20).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.TokenVersion).HasColumnName("token_version").HasDefaultValue(1u);
            e.Property(x => x.LastLoginAt).HasColumnName("last_login_at").HasColumnType("datetime(6)");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");

            // مفتاح بديل مركب لدعم العلاقة المركبة مع Employee
            e.HasAlternateKey(x => new { x.AccountId, x.AccountKind });
        });

        // 2. role
        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("role");
            e.HasKey(x => x.RoleId);
            e.Property(x => x.RoleId).HasColumnName("role_id").ValueGeneratedOnAdd();
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
            e.Property(x => x.IsSystem).HasColumnName("is_system").HasDefaultValue(false);
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        });

        // 3. permission
        modelBuilder.Entity<Permission>(e =>
        {
            e.ToTable("permission");
            e.HasKey(x => x.PermissionId);
            e.Property(x => x.PermissionId).HasColumnName("permission_id").ValueGeneratedOnAdd();
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Module).HasColumnName("module").HasMaxLength(50).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
        });

        // 4. employee
        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("employee");
            e.HasKey(x => x.EmployeeId);
            e.Property(x => x.EmployeeId).HasColumnName("employee_id").ValueGeneratedOnAdd();
            e.Property(x => x.AccountId).HasColumnName("account_id").IsRequired();
            e.HasIndex(x => x.AccountId).IsUnique();
            e.Property(x => x.AccountKind).HasColumnName("account_kind").HasMaxLength(20).HasDefaultValue("EMPLOYEE").IsRequired();
            e.Property(x => x.RoleId).HasColumnName("role_id").IsRequired();
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(30);
            e.Property(x => x.JobTitle).HasColumnName("job_title").HasMaxLength(100);
            e.Property(x => x.HiredAt).HasColumnName("hired_at").HasColumnType("datetime(6)");

            // ربط مركب مع UserAccount لضمان أن الحساب من نوع EMPLOYEE
            e.HasOne(x => x.Account)
             .WithOne(a => a.Employee)
             .HasForeignKey<Employee>(x => new { x.AccountId, x.AccountKind })
             .HasPrincipalKey<UserAccount>(a => new { a.AccountId, a.AccountKind })
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Role)
             .WithMany(r => r.Employees)
             .HasForeignKey(x => x.RoleId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // 5. role_permission
        modelBuilder.Entity<RolePermission>(e =>
        {
            e.ToTable("role_permission");
            e.HasKey(x => new { x.RoleId, x.PermissionId });
            e.Property(x => x.RoleId).HasColumnName("role_id");
            e.Property(x => x.PermissionId).HasColumnName("permission_id");
            e.Property(x => x.IsAllowedForRole).HasColumnName("is_allowed_for_role").HasDefaultValue(true);
            e.Property(x => x.IsDefaultGranted).HasColumnName("is_default_granted").HasDefaultValue(true);

            e.HasOne(x => x.Role).WithMany(r => r.RolePermissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permission).WithMany(p => p.RolePermissions).HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Cascade);
        });

        // 6. employee_permission
        modelBuilder.Entity<EmployeePermission>(e =>
        {
            e.ToTable("employee_permission");
            e.HasKey(x => new { x.EmployeeId, x.PermissionId });
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.PermissionId).HasColumnName("permission_id");
            e.Property(x => x.IsGranted).HasColumnName("is_granted").IsRequired();
            e.Property(x => x.UpdatedBy).HasColumnName("updated_by");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");

            e.HasOne(x => x.Employee).WithMany(emp => emp.CustomPermissions).HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Permission).WithMany(p => p.EmployeePermissions).HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Cascade);
        });

        // 7. history_event
        modelBuilder.Entity<HistoryEvent>(e =>
        {
            e.ToTable("history_event");
            e.HasKey(x => x.EventId);
            e.Property(x => x.EventId).HasColumnName("event_id").ValueGeneratedOnAdd();
            e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(60).IsRequired();
            e.Property(x => x.EntityId).HasColumnName("entity_id").IsRequired();
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(50).IsRequired();
            e.Property(x => x.ActorId).HasColumnName("actor_id");
            e.Property(x => x.EventAt).HasColumnName("event_at").HasColumnType("datetime(6)");
            e.Property(x => x.BeforeValues).HasColumnName("before_values").HasColumnType("json");
            e.Property(x => x.AfterValues).HasColumnName("after_values").HasColumnType("json");
            e.Property(x => x.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
            e.Property(x => x.Note).HasColumnName("note").HasMaxLength(255);
        });
    }


    
           

       
      
}