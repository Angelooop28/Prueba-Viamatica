using Isp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isp.Infrastructure.Persistence.Configurations;

public sealed class CashConfiguration : IEntityTypeConfiguration<Cash>
{
    public void Configure(EntityTypeBuilder<Cash> builder)
    {
        builder.ToTable("cashes");
        builder.HasKey(x => x.CashId);
        builder.Property(x => x.CashDescription).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.ActiveUserId);

        builder.HasOne(x => x.ActiveUser)
            .WithMany()
            .HasForeignKey(x => x.ActiveUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class UserCashConfiguration : IEntityTypeConfiguration<UserCash>
{
    public void Configure(EntityTypeBuilder<UserCash> builder)
    {
        builder.ToTable("user_cashes");
        builder.HasKey(x => new { x.UserId, x.CashId });
        builder.HasIndex(x => x.CashId);
        builder.HasQueryFilter(x => !x.User.IsDeleted && !x.Cash.IsDeleted);

        builder.HasOne(x => x.User)
            .WithMany(u => u.UserCashes)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Cash)
            .WithMany(c => c.UserCashes)
            .HasForeignKey(x => x.CashId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AttentionTypeConfiguration : IEntityTypeConfiguration<AttentionType>
{
    public void Configure(EntityTypeBuilder<AttentionType> builder)
    {
        builder.ToTable("attention_types");
        builder.HasKey(x => x.AttentionTypeId);
        builder.Property(x => x.AttentionTypeId).HasMaxLength(2);
        builder.Property(x => x.Description).HasMaxLength(80).IsRequired();
    }
}

public sealed class AttentionStatusConfiguration : IEntityTypeConfiguration<AttentionStatus>
{
    public void Configure(EntityTypeBuilder<AttentionStatus> builder)
    {
        builder.ToTable("attention_statuses");
        builder.HasKey(x => x.StatusId);
        builder.Property(x => x.StatusId).HasMaxLength(3);
        builder.Property(x => x.Description).HasMaxLength(50).IsRequired();
    }
}

public sealed class TurnConfiguration : IEntityTypeConfiguration<Turn>
{
    public void Configure(EntityTypeBuilder<Turn> builder)
    {
        builder.ToTable("turns");
        builder.HasKey(x => x.TurnId);
        builder.Property(x => x.Description).HasMaxLength(6).IsRequired();
        builder.Property(x => x.AttentionTypeId).HasMaxLength(2).IsRequired();
        builder.Property(x => x.StatusId).HasMaxLength(3).IsRequired();

        builder.HasIndex(x => x.Description).IsUnique();
        builder.HasIndex(x => x.TurnDate);
        builder.HasIndex(x => x.CashId);
        builder.HasIndex(x => new { x.CashId, x.TurnDate, x.StatusId });
        builder.HasIndex(x => x.UserGestorId);
        builder.HasIndex(x => x.AttentionTypeId);
        builder.HasIndex(x => x.StatusId);
        builder.HasIndex(x => x.AttendedByUserId);

        builder.HasOne(x => x.Cash)
            .WithMany()
            .HasForeignKey(x => x.CashId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.UserGestor)
            .WithMany()
            .HasForeignKey(x => x.UserGestorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AttentionType)
            .WithMany()
            .HasForeignKey(x => x.AttentionTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AttendedBy)
            .WithMany()
            .HasForeignKey(x => x.AttendedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttentionConfiguration : IEntityTypeConfiguration<Attention>
{
    public void Configure(EntityTypeBuilder<Attention> builder)
    {
        builder.ToTable("attentions");
        builder.HasKey(x => x.AttentionId);
        builder.Property(x => x.AttentionTypeId).HasMaxLength(2).IsRequired();
        builder.Property(x => x.StatusId).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => x.TurnId);
        builder.HasIndex(x => x.ClientId);
        builder.HasIndex(x => x.AttentionTypeId);
        builder.HasIndex(x => x.StatusId);

        builder.HasOne(x => x.Turn)
            .WithMany(t => t.Attentions)
            .HasForeignKey(x => x.TurnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Client)
            .WithMany()
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AttentionType)
            .WithMany()
            .HasForeignKey(x => x.AttentionTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
