using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Application.Common.Models;
using Isp.Application.Features.Cashes;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Payments;

public sealed record PaymentDto(
    int PaymentId,
    DateTime PaymentDate,
    decimal Amount,
    int ClientId,
    string ClientName,
    string ClientIdentification,
    int ContractId,
    string ServiceName);

public sealed record PaymentQuery : PagedQuery
{
    public int? ClientId { get; init; }
    public int? ContractId { get; init; }
    public string? Identification { get; init; }
}

public sealed record CreatePaymentRequest(int ContractId, decimal Amount);

public sealed record UpdatePaymentRequest(decimal Amount);

public sealed class CreatePaymentRequestValidator : AbstractValidator<CreatePaymentRequest>
{
    public CreatePaymentRequestValidator()
    {
        RuleFor(x => x.ContractId).GreaterThan(0).WithMessage("Debe seleccionar un contrato.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("El monto debe ser mayor a 0.")
            .LessThan(100000).WithMessage("El monto no puede superar 99999.99.");
    }
}

public sealed class UpdatePaymentRequestValidator : AbstractValidator<UpdatePaymentRequest>
{
    public UpdatePaymentRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("El monto debe ser mayor a 0.")
            .LessThan(100000).WithMessage("El monto no puede superar 99999.99.");
    }
}

public sealed class PaymentService(
    IAppDbContext db,
    ICurrentUserService currentUser,
    CashService cashService,
    IAuditLogger audit,
    IValidator<CreatePaymentRequest> createValidator,
    IValidator<UpdatePaymentRequest> updateValidator)
{
    public async Task<PagedResult<PaymentDto>> GetPagedAsync(PaymentQuery query, CancellationToken cancellationToken)
    {
        var payments = db.Payments.AsNoTracking();

        if (query.ClientId.HasValue)
        {
            payments = payments.Where(p => p.ClientId == query.ClientId.Value);
        }

        if (query.ContractId.HasValue)
        {
            payments = payments.Where(p => p.ContractId == query.ContractId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Identification))
        {
            payments = payments.Where(p => p.Client.Identification == query.Identification.Trim());
        }

        return await Project(payments.OrderByDescending(p => p.PaymentDate)).ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<PaymentDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await Project(db.Payments.AsNoTracking().Where(p => p.PaymentId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Pago no encontrado.");

    public async Task<PaymentDto> CreateAsync(CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.IsInRole(RoleNames.Cajero))
        {
            await cashService.RequireOpenCashAsync(cancellationToken);
        }

        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var contract = await db.Contracts.AsNoTracking()
            .Where(c => c.ContractId == request.ContractId)
            .Select(c => new { c.ContractId, c.ClientId, c.StatusId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Contrato no encontrado.");

        if (!ContractStatusCodes.Operable.Contains(contract.StatusId))
        {
            throw new BusinessRuleException("Solo se pueden registrar pagos sobre contratos vigentes o renovados.");
        }

        var payment = new Payment
        {
            ContractId = contract.ContractId,
            ClientId = contract.ClientId,
            Amount = decimal.Round(request.Amount, 2),
            PaymentDate = DateTime.UtcNow
        };

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(Payment), payment.PaymentId, new { payment.ContractId, payment.Amount });
        return await GetByIdAsync(payment.PaymentId, cancellationToken);
    }

    public async Task<PaymentDto> UpdateAsync(int id, UpdatePaymentRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.PaymentId == id, cancellationToken)
            ?? throw new NotFoundException("Pago no encontrado.");

        payment.Amount = decimal.Round(request.Amount, 2);
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Payment), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.PaymentId == id, cancellationToken)
            ?? throw new NotFoundException("Pago no encontrado.");

        payment.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Payment), id);
    }

    private static IQueryable<PaymentDto> Project(IQueryable<Payment> payments) => payments.Select(p => new PaymentDto(
        p.PaymentId,
        p.PaymentDate,
        p.Amount,
        p.ClientId,
        p.Client.Name + " " + p.Client.Lastname,
        p.Client.Identification,
        p.ContractId,
        p.Contract.Service.ServiceName));
}
