using Isp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Isp.Infrastructure.Persistence.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("clients");
        builder.HasKey(x => x.ClientId);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Lastname).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Identification).HasMaxLength(13).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(15).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ReferenceAddress).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => x.Identification).IsUnique();
    }
}

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("services");
        builder.HasKey(x => x.ServiceId);
        builder.Property(x => x.ServiceName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.ServiceDescription).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Price).HasPrecision(10, 2);
    }
}

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(x => x.DeviceId);
        builder.Property(x => x.DeviceName).HasMaxLength(80).IsRequired();
        builder.HasIndex(x => x.ServiceId);

        builder.HasOne(x => x.Service)
            .WithMany(s => s.Devices)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("payment_methods");
        builder.HasKey(x => x.MethodPaymentId);
        builder.Property(x => x.Description).HasMaxLength(50).IsRequired();
    }
}

public sealed class ContractStatusConfiguration : IEntityTypeConfiguration<ContractStatus>
{
    public void Configure(EntityTypeBuilder<ContractStatus> builder)
    {
        builder.ToTable("contract_statuses");
        builder.HasKey(x => x.StatusId);
        builder.Property(x => x.StatusId).HasMaxLength(3);
        builder.Property(x => x.Description).HasMaxLength(50).IsRequired();
    }
}

public sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ToTable("contracts");
        builder.HasKey(x => x.ContractId);
        builder.Property(x => x.StatusId).HasMaxLength(3).IsRequired();

        builder.HasIndex(x => x.ClientId);
        builder.HasIndex(x => x.ServiceId);
        builder.HasIndex(x => x.StatusId);
        builder.HasIndex(x => x.MethodPaymentId);
        builder.HasIndex(x => x.ParentContractId);

        builder.HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Client)
            .WithMany(c => c.Contracts)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PaymentMethod)
            .WithMany()
            .HasForeignKey(x => x.MethodPaymentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ParentContract)
            .WithMany()
            .HasForeignKey(x => x.ParentContractId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(x => x.PaymentId);
        builder.Property(x => x.Amount).HasPrecision(10, 2);

        builder.HasIndex(x => x.ClientId);
        builder.HasIndex(x => x.ContractId);
        builder.HasIndex(x => x.PaymentDate);

        builder.HasOne(x => x.Client)
            .WithMany()
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Contract)
            .WithMany(c => c.Payments)
            .HasForeignKey(x => x.ContractId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
