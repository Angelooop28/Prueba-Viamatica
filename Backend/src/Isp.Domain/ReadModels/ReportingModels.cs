namespace Isp.Domain.ReadModels;

public sealed record WelcomeSummary(long AttendedToday, long PendingToday, long TotalToday);

public sealed class DashboardMetrics
{
    public UserMetrics Users { get; init; } = new();
    public TotalsMetrics Totals { get; init; } = new();
    public List<RoleCount> UsersByRole { get; init; } = [];
    public List<CashActivity> Cashes { get; init; } = [];
    public List<CashierActivity> Cashiers { get; init; } = [];
    public List<GestorActivity> Gestores { get; init; } = [];
    public List<DailyTurns> TurnsByDay { get; init; } = [];
    public List<StatusCount> TurnsByStatus { get; init; } = [];
}

public sealed class UserMetrics
{
    public int Total { get; init; }
    public int SessionActive { get; init; }
    public int SessionInactive { get; init; }
    public int Active { get; init; }
    public int Inactive { get; init; }
    public int Blocked { get; init; }
    public int Pending { get; init; }
    public int CreatedInRange { get; init; }
}

public sealed class TotalsMetrics
{
    public int TurnsTotal { get; init; }
    public int TurnsAttended { get; init; }
    public int ContractsCreated { get; init; }
    public decimal PaymentsAmount { get; init; }
}

public sealed record RoleCount(string Role, int Total);

public sealed record StatusCount(string Status, int Total);

public sealed record DailyTurns(DateOnly Date, int Total, int Attended);

public sealed record CashActivity(
    int CashId,
    string Description,
    bool Active,
    bool IsOpen,
    string? ActiveUsername,
    int AssignedCashiers,
    int TurnsTotal,
    int TurnsAttended);

public sealed record CashierActivity(
    int UserId,
    string Username,
    string StatusId,
    bool IsSessionActive,
    string? Cashes,
    int TurnsAttended);

public sealed record GestorActivity(
    int UserId,
    string Username,
    string StatusId,
    bool IsSessionActive,
    int TurnsCreated,
    int UsersCreated);
