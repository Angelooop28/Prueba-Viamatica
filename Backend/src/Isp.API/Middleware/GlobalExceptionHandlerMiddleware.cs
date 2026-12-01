using System.Text.Json;
using FluentValidation;
using Isp.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Serilog;

namespace Isp.API.Middleware;

public sealed class GlobalExceptionHandlerMiddleware(RequestDelegate next, IHostEnvironment env)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (status, title, detail, errors) = exception switch
        {
            ValidationException vex => (
                StatusCodes.Status400BadRequest,
                "Error de validación",
                vex.Errors.FirstOrDefault()?.ErrorMessage ?? "Uno o más campos contienen errores de validación.",
                vex.Errors
                    .GroupBy(e => string.IsNullOrEmpty(e.PropertyName) ? "general" : char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray())),
            BusinessRuleException brex => (StatusCodes.Status400BadRequest, "Regla de negocio no cumplida", brex.Message, null),
            UnauthorizedException uex => (StatusCodes.Status401Unauthorized, "No autorizado", uex.Message, null),
            ForbiddenException fex => (StatusCodes.Status403Forbidden, "Acceso denegado", fex.Message, null),
            NotFoundException nfex => (StatusCodes.Status404NotFound, "Recurso no encontrado", nfex.Message, null),
            ConflictException cex => (StatusCodes.Status409Conflict, "Conflicto de concurrencia o estado", cex.Message, null),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Conflicto de concurrencia",
                "El registro fue modificado simultáneamente por otro operador. Recargue e intente de nuevo.",
                null),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => (
                StatusCodes.Status409Conflict,
                "Registro duplicado",
                "Ya existe un registro con los mismos datos únicos.",
                null),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } => (
                StatusCodes.Status409Conflict,
                "Referencia activa",
                "No se puede completar la operación porque existen registros relacionados.",
                null),
            BadHttpRequestException bhrex => (StatusCodes.Status400BadRequest, "Solicitud inválida", bhrex.Message, null),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Error interno del servidor",
                env.IsDevelopment() ? exception.Message : "Ocurrió un error inesperado al procesar la solicitud.",
                (IDictionary<string, string[]>?)null)
        };

        if (status >= 500)
        {
            Log.Error(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else if (status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden or StatusCodes.Status409Conflict)
        {
            Log.Warning("Request rejected ({Status}) on {Method} {Path}: {Detail}", status, context.Request.Method, context.Request.Path, detail);
        }

        ProblemDetails problem = errors is not null
            ? new ValidationProblemDetails(errors)
            {
                Type = $"https://httpstatuses.io/{status}",
                Title = title,
                Status = status,
                Detail = detail,
                Instance = context.Request.Path
            }
            : new ProblemDetails
            {
                Type = $"https://httpstatuses.io/{status}",
                Title = title,
                Status = status,
                Detail = detail,
                Instance = context.Request.Path
            };

        problem.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = status;
        await context.Response.WriteAsync(JsonSerializer.Serialize<object>(problem, JsonOptions));
    }
}
