using System.Text.Json;
using Dapper;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Isp.Domain.Interfaces;
using Isp.Domain.ReadModels;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Isp.Infrastructure.Persistence.Repositories;

public sealed class DapperTurnRepository(IConfiguration configuration) : ITurnRepository
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is not configured.");

    public async Task<Turn> GenerateNextTurnAsync(string attentionTypeId, int cashId, int gestorUserId, CancellationToken cancellationToken)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                turn_id AS TurnId,
                description AS Description,
                turn_date AS TurnDate,
                cash_id AS CashId,
                user_gestor_id AS UserGestorId,
                attention_type_id AS AttentionTypeId,
                status_id AS StatusId,
                attended_by_user_id AS AttendedByUserId,
                is_deleted AS IsDeleted
            FROM fn_generate_next_turn(@AttentionTypeId, @CashId, @UserGestorId);
            """;

        try
        {
            var cmd = new CommandDefinition(
                sql,
                new { AttentionTypeId = attentionTypeId, CashId = cashId, UserGestorId = gestorUserId },
                cancellationToken: cancellationToken);

            var turn = await conn.QuerySingleOrDefaultAsync<Turn>(cmd);
            return turn ?? throw new BusinessRuleException("No fue posible generar el turno.");
        }
        catch (PostgresException pgEx) when (pgEx.MessageText.StartsWith("ISP_ERR:", StringComparison.Ordinal))
        {
            throw new BusinessRuleException(pgEx.MessageText["ISP_ERR:".Length..]);
        }
    }
}

public sealed class DapperReportingRepository(IConfiguration configuration) : IReportingRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is not configured.");

    private sealed record WelcomeRow(long AttendedToday, long PendingToday, long TotalToday);

    public async Task<DashboardMetrics> GetAdminDashboardMetricsAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        const string sql = "SELECT fn_get_admin_dashboard_metrics(@StartDate::DATE, @EndDate::DATE)::TEXT;";
        var cmd = new CommandDefinition(
            sql,
            new
            {
                StartDate = startDate.ToString("yyyy-MM-dd"),
                EndDate = endDate.ToString("yyyy-MM-dd")
            },
            cancellationToken: cancellationToken);

        var json = await conn.ExecuteScalarAsync<string>(cmd);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new DashboardMetrics();
        }

        return JsonSerializer.Deserialize<DashboardMetrics>(json, JsonOptions) ?? new DashboardMetrics();
    }

    public async Task<WelcomeSummary> GetWelcomeSummaryAsync(int userId, string roleName, CancellationToken cancellationToken)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                attended_today AS AttendedToday,
                pending_today AS PendingToday,
                total_today AS TotalToday
            FROM fn_get_welcome_summary(@UserId, @RoleName);
            """;

        var cmd = new CommandDefinition(sql, new { UserId = userId, RoleName = roleName }, cancellationToken: cancellationToken);
        var row = await conn.QuerySingleOrDefaultAsync<WelcomeRow>(cmd);
        return row is null ? new WelcomeSummary(0, 0, 0) : new WelcomeSummary(row.AttendedToday, row.PendingToday, row.TotalToday);
    }
}
