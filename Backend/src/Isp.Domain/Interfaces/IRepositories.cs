using Isp.Domain.Entities;
using Isp.Domain.ReadModels;

namespace Isp.Domain.Interfaces;

/// <summary>Operaciones de turnos delegadas a funciones PL/pgSQL.</summary>
public interface ITurnRepository
{
    Task<Turn> GenerateNextTurnAsync(string attentionTypeId, int cashId, int gestorUserId, CancellationToken cancellationToken);
}

/// <summary>Consultas analíticas delegadas a funciones PL/pgSQL.</summary>
public interface IReportingRepository
{
    Task<DashboardMetrics> GetAdminDashboardMetricsAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<WelcomeSummary> GetWelcomeSummaryAsync(int userId, string roleName, CancellationToken cancellationToken);
}
