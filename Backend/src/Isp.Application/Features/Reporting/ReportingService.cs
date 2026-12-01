using Isp.Application.Common.Interfaces;
using Isp.Application.Features.Auth;
using Isp.Application.Features.Users;
using Isp.Domain.Constants;
using Isp.Domain.Exceptions;
using Isp.Domain.Interfaces;
using Isp.Domain.ReadModels;

namespace Isp.Application.Features.Reporting;

public sealed record WelcomeDto(
    UserProfileDto User,
    long AttendedToday,
    long PendingToday,
    long TotalToday,
    IReadOnlyList<UserDto> PendingUsers);

public sealed record DashboardQuery(DateOnly? StartDate, DateOnly? EndDate);

public sealed class ReportingService(
    IReportingRepository reportingRepository,
    ICurrentUserService currentUser,
    IBusinessClock clock,
    AuthService authService,
    UserService userService)
{
    public async Task<WelcomeDto> GetWelcomeAsync(CancellationToken cancellationToken)
    {
        var profile = await authService.GetProfileAsync(currentUser.UserId, cancellationToken);
        var summary = await reportingRepository.GetWelcomeSummaryAsync(currentUser.UserId, currentUser.Role, cancellationToken);

        IReadOnlyList<UserDto> pendingUsers = currentUser.IsInRole(RoleNames.Gestor)
            ? await userService.GetPendingCreatedByMeAsync(cancellationToken)
            : [];

        return new WelcomeDto(profile, summary.AttendedToday, summary.PendingToday, summary.TotalToday, pendingUsers);
    }

    public async Task<DashboardMetrics> GetDashboardAsync(DashboardQuery query, CancellationToken cancellationToken)
    {
        var end = query.EndDate ?? clock.Today;
        var start = query.StartDate ?? end.AddDays(-29);

        if (start > end)
        {
            throw new BusinessRuleException("La fecha inicial no puede ser mayor que la fecha final.");
        }

        return await reportingRepository.GetAdminDashboardMetricsAsync(start, end, cancellationToken);
    }
}
