using Isp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isp.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(x => x.RolId);
        builder.Property(x => x.RolId).HasColumnName("rol_id");
        builder.Property(x => x.RolName).HasColumnName("rol_name").HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.RolName).IsUnique();
    }
}

public sealed class UserStatusConfiguration : IEntityTypeConfiguration<UserStatus>
{
    public void Configure(EntityTypeBuilder<UserStatus> builder)
    {
        builder.ToTable("user_statuses");
        builder.HasKey(x => x.StatusId);
        builder.Property(x => x.StatusId).HasColumnName("status_id").HasMaxLength(3);
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(50).IsRequired();
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.Username).HasMaxLength(20).IsRequired();
        builder.Property(x => x.EmailEncrypted).HasMaxLength(500).IsRequired();
        builder.Property(x => x.EmailHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.IdentificationEncrypted).HasMaxLength(500).IsRequired();
        builder.Property(x => x.IdentificationHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        builder.Property(x => x.StatusId).HasMaxLength(3).IsRequired();

        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasIndex(x => x.EmailHash).IsUnique();
        builder.HasIndex(x => x.IdentificationHash).IsUnique();
        builder.HasIndex(x => x.RolId);
        builder.HasIndex(x => x.StatusId);
        builder.HasIndex(x => x.UserCreate);

        builder.HasOne(x => x.Role)
            .WithMany(r => r.Users)
            .HasForeignKey(x => x.RolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MenuConfiguration : IEntityTypeConfiguration<Menu>
{
    public void Configure(EntityTypeBuilder<Menu> builder)
    {
        builder.ToTable("menus");
        builder.HasKey(x => x.MenuId);
        builder.Property(x => x.Title).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Icon).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Route).HasMaxLength(100).IsRequired();
    }
}

public sealed class RoleMenuConfiguration : IEntityTypeConfiguration<RoleMenu>
{
    public void Configure(EntityTypeBuilder<RoleMenu> builder)
    {
        builder.ToTable("role_menus");
        builder.HasKey(x => new { x.RolId, x.MenuId });
        builder.HasIndex(x => x.MenuId);
        builder.HasQueryFilter(x => !x.Menu.IsDeleted);

        builder.HasOne(x => x.Role)
            .WithMany(r => r.RoleMenus)
            .HasForeignKey(x => x.RolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Menu)
            .WithMany(m => m.RoleMenus)
            .HasForeignKey(x => x.MenuId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
