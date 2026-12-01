using Isp.Domain.Common;

namespace Isp.Domain.Entities;

public class Client : ISoftDeletable
{
    public int ClientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Lastname { get; set; } = string.Empty;
    public string Identification { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ReferenceAddress { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }

    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}

public class Service : ISoftDeletable
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ServiceDescription { get; set; } = string.Empty;
    public int SpeedMbps { get; set; }
    public decimal Price { get; set; }
    public bool IsDeleted { get; set; }

    public ICollection<Device> Devices { get; set; } = new List<Device>();
}

public class Device : ISoftDeletable
{
    public int DeviceId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public bool IsDeleted { get; set; }

    public Service Service { get; set; } = null!;
}

public class PaymentMethod : ISoftDeletable
{
    public int MethodPaymentId { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public class ContractStatus
{
    public string StatusId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class Contract : ISoftDeletable
{
    public int ContractId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int ServiceId { get; set; }
    public string StatusId { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int MethodPaymentId { get; set; }
    public int? ParentContractId { get; set; }
    public bool IsDeleted { get; set; }

    public Service Service { get; set; } = null!;
    public ContractStatus Status { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public PaymentMethod PaymentMethod { get; set; } = null!;
    public Contract? ParentContract { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class Payment : ISoftDeletable
{
    public int PaymentId { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public int ClientId { get; set; }
    public int ContractId { get; set; }
    public bool IsDeleted { get; set; }

    public Client Client { get; set; } = null!;
    public Contract Contract { get; set; } = null!;
}
