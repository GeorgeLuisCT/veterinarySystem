using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetSaas.Modules.Branches.Domain;
using VetSaas.Modules.Employees.Domain;
using VetSaas.Modules.Users.Domain;

namespace VetSaas.Shared.Infrastructure.Persistence
{
    public partial class TenantDbContext
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<VetSaas.Modules.Audit.AuditLog> AuditLogs => Set<VetSaas.Modules.Audit.AuditLog>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<EmployeeBranch> EmployeeBranches => Set<EmployeeBranch>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<Laboratory> Laboratories => Set<Laboratory>();
        public DbSet<OperatingRoom> OperatingRooms => Set<OperatingRoom>();
    }
}

namespace VetSaas.Modules.Users.Infrastructure
{
    public sealed class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.Property(u => u.Email).HasMaxLength(160);
            builder.HasIndex(u => u.Email).IsUnique();
            builder.Property(u => u.PasswordChangedAt).HasColumnType("timestamp with time zone");
            builder.HasIndex(u => u.EmployeeId).IsUnique();
            builder.HasOne(u => u.Employee).WithOne().HasForeignKey<User>(u => u.EmployeeId);
            builder.HasMany(u => u.Roles).WithMany().UsingEntity(join => join.ToTable("user_roles"));
        }
    }

    public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.Property(t => t.TokenHash).HasMaxLength(64);
            builder.Property(t => t.RevokedReason).HasMaxLength(30);
            builder.Property(t => t.CreatedByIp).HasMaxLength(64);
            builder.Property(t => t.CreatedAt).HasColumnType("timestamp with time zone");
            builder.Property(t => t.ExpiresAt).HasColumnType("timestamp with time zone");
            builder.Property(t => t.RevokedAt).HasColumnType("timestamp with time zone");
            builder.HasIndex(t => t.TokenHash).IsUnique();
            builder.HasIndex(t => t.FamilyId);
            builder.HasIndex(t => t.UserId);
            builder.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
    {
        public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
        {
            builder.Property(t => t.TokenHash).HasMaxLength(64);
            builder.Property(t => t.RequestedIp).HasMaxLength(64);
            builder.Property(t => t.CreatedAt).HasColumnType("timestamp with time zone");
            builder.Property(t => t.ExpiresAt).HasColumnType("timestamp with time zone");
            builder.Property(t => t.UsedAt).HasColumnType("timestamp with time zone");
            builder.Property(t => t.InvalidatedAt).HasColumnType("timestamp with time zone");
            builder.HasIndex(t => t.TokenHash).IsUnique();
            builder.HasIndex(t => t.UserId);
            builder.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.Property(r => r.Code).HasMaxLength(60);
            builder.Property(r => r.Name).HasMaxLength(80);
            builder.Property(r => r.Description).HasMaxLength(250);
            builder.Property(r => r.Permissions).HasColumnType("text[]");
            builder.HasIndex(r => r.Code).IsUnique();
            builder.HasIndex(r => r.Name).IsUnique();
        }
    }

    public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
    {
        public void Configure(EntityTypeBuilder<Employee> builder)
        {
            builder.HasIndex(e => e.Email).IsUnique();
            builder.HasMany(e => e.EmployeeBranches).WithOne(eb => eb.Employee)
                .HasForeignKey(eb => eb.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
    {
        public void Configure(EntityTypeBuilder<Branch> builder)
        {
            builder.HasIndex(b => b.Name).IsUnique();
            builder.HasMany(b => b.EmployeeBranches).WithOne(eb => eb.Branch)
                .HasForeignKey(eb => eb.BranchId).OnDelete(DeleteBehavior.Cascade);
            builder.HasMany(b => b.OperatingRooms).WithOne(room => room.Branch)
                .HasForeignKey(room => room.BranchId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> builder) => builder.HasIndex(c => c.Name).IsUnique();
    }

    public sealed class LaboratoryConfiguration : IEntityTypeConfiguration<Laboratory>
    {
        public void Configure(EntityTypeBuilder<Laboratory> builder) => builder.HasIndex(l => l.Name).IsUnique();
    }
}
