using FluentValidation;
using Isp.Application.Common.Models;

namespace Isp.Application.Features.Turns;

public sealed record TurnDto(
    int TurnId,
    string Description,
    DateTime TurnDate,
    int CashId,
    string CashDescription,
    string AttentionTypeId,
    string AttentionTypeDescription,
    string StatusId,
    string StatusDescription,
    int UserGestorId,
    string GestorUsername,
    int? AttendedByUserId,
    string? AttendedByUsername);

public sealed record TurnQuery : PagedQuery
{
    public DateOnly? Date { get; init; }
    public int? CashId { get; init; }
    public string? StatusId { get; init; }
    public string? AttentionTypeId { get; init; }
}

public sealed record CreateTurnRequest(int CashId, string AttentionTypeId);

public sealed record UpdateTurnRequest(int CashId);

public sealed record CompleteTurnRequest(int? ClientId, string? Notes);

public sealed class CreateTurnRequestValidator : AbstractValidator<CreateTurnRequest>
{
    public CreateTurnRequestValidator()
    {
        RuleFor(x => x.CashId).GreaterThan(0).WithMessage("Debe seleccionar una caja.");
        RuleFor(x => x.AttentionTypeId).NotEmpty().WithMessage("Debe seleccionar el tipo de atención.")
            .Matches("^[A-Z]{2}$").WithMessage("El tipo de atención debe tener 2 letras mayúsculas.");
    }
}

public sealed class CompleteTurnRequestValidator : AbstractValidator<CompleteTurnRequest>
{
    public CompleteTurnRequestValidator()
    {
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Las observaciones no pueden superar 500 caracteres.");
    }
}
