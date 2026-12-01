using Isp.Application.Common.Interfaces;
using Serilog;

namespace Isp.Infrastructure.Logging;

public static class LogCategories
{
    public const string CategoryProperty = "LogCategory";
    public const string Audit = "Audit";
    public const string Security = "Security";
}

public sealed class SerilogAuditLogger(ICurrentUserService currentUser) : IAuditLogger
{
    private static readonly ILogger AuditLog = Log.ForContext(LogCategories.CategoryProperty, LogCategories.Audit);

    public void Created(string entity, object id, object? data = null) =>
        AuditLog.Information("CRUD CREATE Entity={Entity} Id={Id} Actor={Actor} Data={@Data}", entity, id, currentUser.Username, data);

    public void Updated(string entity, object id, object? data = null) =>
        AuditLog.Information("CRUD UPDATE Entity={Entity} Id={Id} Actor={Actor} Data={@Data}", entity, id, currentUser.Username, data);

    public void Deleted(string entity, object id) =>
        AuditLog.Information("CRUD DELETE Entity={Entity} Id={Id} Actor={Actor}", entity, id, currentUser.Username);
}

public sealed class SerilogSecurityLogger : ISecurityLogger
{
    private static readonly ILogger SecurityLog = Log.ForContext(LogCategories.CategoryProperty, LogCategories.Security);

    public void LoginSucceeded(string username) =>
        SecurityLog.Information("AUTH LOGIN_SUCCESS Username={Username}", username);

    public void LoginFailed(string username, string reason) =>
        SecurityLog.Warning("AUTH LOGIN_FAILED Username={Username} Reason={Reason}", username, reason);

    public void Logout(string username) =>
        SecurityLog.Information("AUTH LOGOUT Username={Username}", username);

    public void PasswordRecovered(string username) =>
        SecurityLog.Information("AUTH PASSWORD_RECOVERED Username={Username}", username);

    public void Warning(string message, params object[] args) =>
        SecurityLog.Warning(message, args);
}
