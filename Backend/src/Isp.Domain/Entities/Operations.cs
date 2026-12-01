using Isp.Domain.Common;

namespace Isp.Domain.Entities;

public class Cash : ISoftDeletable
{
    public int CashId { get; set; }
    public string CashDescription { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public int? ActiveUserId { get; set; }
    public bool IsDeleted { get; set; }

    public User? ActiveUser { get; set; }
    public ICollection<UserCash> UserCashes { get; set; } = new List<UserCash>();
}

public class UserCash
{
    public int UserId { get; set; }
    public int CashId { get; set; }

    public User User { get; set; } = null!;
    public Cash Cash { get; set; } = null!;
}

public class AttentionType : ISoftDeletable
{
    public string AttentionTypeId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public class AttentionStatus
{
    public string StatusId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class Turn : ISoftDeletable
{
    public int TurnId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime TurnDate { get; set; }
    public int CashId { get; set; }
    public int UserGestorId { get; set; }
    public string AttentionTypeId { get; set; } = string.Empty;
    public string StatusId { get; set; } = string.Empty;
    public int? AttendedByUserId { get; set; }
    public bool IsDeleted { get; set; }

    public Cash Cash { get; set; } = null!;
    public User UserGestor { get; set; } = null!;
    public AttentionType AttentionType { get; set; } = null!;
    public AttentionStatus Status { get; set; } = null!;
    public User? AttendedBy { get; set; }
    public ICollection<Attention> Attentions { get; set; } = new List<Attention>();
}

public class Attention : ISoftDeletable
{
    public int AttentionId { get; set; }
    public int TurnId { get; set; }
    public int? ClientId { get; set; }
    public string AttentionTypeId { get; set; } = string.Empty;
    public string StatusId { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }

    public Turn Turn { get; set; } = null!;
    public Client? Client { get; set; }
    public AttentionType AttentionType { get; set; } = null!;
    public AttentionStatus Status { get; set; } = null!;
}
