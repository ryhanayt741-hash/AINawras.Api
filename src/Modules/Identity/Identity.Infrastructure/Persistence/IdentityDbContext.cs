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
            e.ToTable("user_account", t =>
                t.HasCheckConstraint("CK_user_account_kind", "account_kind IN ('EMPLOYEE', 'TRADER')"));

            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasColumnName("user_id").ValueGeneratedOnAdd();
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(120).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
            e.Property(x => x.AccountKind).HasColumnName("account_kind").HasMaxLength(15).IsRequired();
            e.Property(x => x.TokenVersion).HasColumnName("token_version").HasDefaultValue(1u).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").IsRequired();

            // مفتاح بديل مركب لدعم العلاقة المركبة مع Employee و Trader
            e.HasAlternateKey(x => new { x.UserId, x.AccountKind });
        });

        // 2. role
        modelBuilder.Entity<Role>(e =>
        {
            e.ToTable("role");
            e.HasKey(x => x.RoleId);
            e.Property(x => x.RoleId).HasColumnName("role_id").ValueGeneratedOnAdd();
            e.Property(x => x.RoleName).HasColumnName("role_name").HasMaxLength(80).IsRequired();
            e.HasIndex(x => x.RoleName).IsUnique();
            e.Property(x => x.IsSystem).HasColumnName("is_system").HasDefaultValue(false).IsRequired();
        });

        // 3. permission
        modelBuilder.Entity<Permission>(e =>
        {
            e.ToTable("permission");
            e.HasKey(x => x.PermissionId);
            e.Property(x => x.PermissionId).HasColumnName("permission_id").ValueGeneratedOnAdd();
            e.Property(x => x.SectionCode).HasColumnName("section_code").HasMaxLength(40).IsRequired();
            e.Property(x => x.ActionCode).HasColumnName("action_code").HasMaxLength(40).IsRequired();
            e.Property(x => x.IsSpecial).HasColumnName("is_special").HasDefaultValue(false).IsRequired();

            // UK1: منع تكرار نفس الفعل في نفس القسم
            e.HasIndex(x => new { x.SectionCode, x.ActionCode }).IsUnique();
        });

        // 4. employee (IS-A user_account)
        modelBuilder.Entity<Employee>(e =>
        {
        e.ToTable("employee", t =>
            t.HasCheckConstraint("CK_employee_account_kind", "account_kind = 'EMPLOYEE'"));

        // Shared Primary Key (user_id)
        e.HasKey(x => x.UserId);
        e.Property(x => x.UserId).HasColumnName("user_id").ValueGeneratedNever();
        e.Property(x => x.AccountKind).HasColumnName("account_kind").HasMaxLength(15).HasDefaultValue("EMPLOYEE").IsRequired();
        e.Property(x => x.RoleId).HasColumnName("role_id").IsRequired();
        e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(30);
            // ربط مركب (1-to-1) مع UserAccount لضمان أن الحساب من نوع EMPLOYEE
            e.HasOne(x => x.Account)
             .WithOne(a => a.Employee)
             .HasForeignKey<Employee>(x => new { x.UserId, x.AccountKind })
             .HasPrincipalKey<UserAccount>(a => new { a.UserId, a.AccountKind })
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Role)
             .WithMany(r => r.Employees)
             .HasForeignKey(x => x.RoleId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // 5. role_permission (جدول كسر)
        modelBuilder.Entity<RolePermission>(e =>
        {
            e.ToTable("role_permission");
            e.HasKey(x => new { x.RoleId, x.PermissionId });
            e.Property(x => x.RoleId).HasColumnName("role_id");
            e.Property(x => x.PermissionId).HasColumnName("permission_id");
            e.Property(x => x.IsDefaultGranted).HasColumnName("is_default_granted").IsRequired();
            e.Property(x => x.IsAllowedForRole).HasColumnName("is_allowed_for_role").IsRequired();

            e.HasOne(x => x.Role)
             .WithMany(r => r.RolePermissions)
             .HasForeignKey(x => x.RoleId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Permission)
             .WithMany(p => p.RolePermissions)
             .HasForeignKey(x => x.PermissionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // 6. employee_permission (جدول كسر للاستثناءات)
        modelBuilder.Entity<EmployeePermission>(e =>
        {
            e.ToTable("employee_permission");
            e.HasKey(x => new { x.EmployeeId, x.PermissionId });
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.PermissionId).HasColumnName("permission_id");
            e.Property(x => x.IsGranted).HasColumnName("is_granted").IsRequired();
            e.Property(x => x.UpdatedBy).HasColumnName("updated_by").IsRequired();
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)").IsRequired();

            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.CustomPermissions)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Permission)
             .WithMany(p => p.EmployeePermissions)
             .HasForeignKey(x => x.PermissionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne<UserAccount>()
             .WithMany()
             .HasForeignKey(x => x.UpdatedBy)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // 7. history_event (Audit Log)
        modelBuilder.Entity<HistoryEvent>(e =>
        {
            e.ToTable("history_event", t =>
                t.HasCheckConstraint("CK_history_event_action",
                    "action IN ('Create', 'Update', 'Delete', 'Approve', 'Reject', 'Cancel', 'Complete', 'Login')"));

            e.HasKey(x => x.EventId);
            e.Property(x => x.EventId).HasColumnName("event_id").ValueGeneratedOnAdd();
            e.Property(x => x.ActorId).HasColumnName("actor_id"); // Nullable (NULL = system)
            e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(40).IsRequired();
            e.Property(x => x.EntityId).HasColumnName("entity_id").IsRequired();
            e.Property(x => x.EventAt).HasColumnName("event_at").HasColumnType("datetime(6)").IsRequired();
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(30).IsRequired();
            e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(255);
            e.Property(x => x.BeforeValues).HasColumnName("before_values").HasColumnType("json");
            e.Property(x => x.AfterValues).HasColumnName("after_values").HasColumnType("json");

            e.HasOne<UserAccount>()
             .WithMany()
             .HasForeignKey(x => x.ActorId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}