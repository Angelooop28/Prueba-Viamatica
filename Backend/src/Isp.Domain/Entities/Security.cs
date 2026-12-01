using Isp.Domain.Common;

namespace Isp.Domain.Entities;

public class Role
{
    public int RolId { get; set; }
    public string RolName { get; set; } = string.Empty;

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();
}

public class UserStatus
{
    public string StatusId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class User : ISoftDeletable
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string EmailEncrypted { get; set; } = string.Empty;
    public string EmailHash { get; set; } = string.Empty;
    public string IdentificationEncrypted { get; set; } = string.Empty;
    public string IdentificationHash { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int RolId { get; set; }
    public string StatusId { get; set; } = string.Empty;
    public int FailedAttempts { get; set; }
    public bool IsSessionActive { get; set; }
    public DateTime CreationDate { get; set; }
    public int? UserCreate { get; set; }
    public int? UserApproval { get; set; }
    public DateTime? DateApproval { get; set; }
    public bool IsDeleted { get; set; }

    public Role Role { get; set; } = null!;
    public UserStatus Status { get; set; } = null!;
    public ICollection<UserCash> UserCashes { get; set; } = new List<UserCash>();
}

public class Menu : ISoftDeletable
{
    public int MenuId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public bool IsDeleted { get; set; }

    public ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();
}

public class RoleMenu
{
    public int RolId { get; set; }
    public int MenuId { get; set; }

    public Role Role { get; set; } = null!;
    public Menu Menu { get; set; } = null!;
}
