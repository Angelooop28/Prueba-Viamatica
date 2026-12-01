using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Application.Common.Models;
using Isp.Application.Features.Cashes;
using Isp.Application.Features.Clients;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Contracts;

public sealed class ContractService(
    IAppDbContext db,
    CashService cashService,
    ClientService clientService,
    IAuditLogger audit,
    IValidator<HireServiceRequest> hireValidator,
    IValidator<ChangeServiceRequest> changeServiceValidator,
    IValidator<ChangePaymentMethodRequest> changePaymentValidator)
{
    public async Task<PagedResult<ContractDto>> GetPagedAsync(ContractQuery query, CancellationToken cancellationToken)
    {
        var contracts = db.Contracts.AsNoTracking();

        if (query.ClientId.HasValue)
        {
            contracts = contracts.Where(c => c.ClientId == query.ClientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Identification))
        {
            contracts = contracts.Where(c => c.Client.Identification == query.Identification.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.StatusId))
        {
            contracts = contracts.Where(c => c.StatusId == query.StatusId);
        }

        return await Project(contracts.OrderByDescending(c => c.StartDate).ThenByDescending(c => c.ContractId))
            .ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<ContractDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await Project(db.Contracts.AsNoTracking().Where(c => c.ContractId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Contrato no encontrado.");

    public async Task<ContractDto> HireAsync(HireServiceRequest request, CancellationToken cancellationToken)
    {
        await cashService.RequireOpenCashAsync(cancellationToken);
        await hireValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureServiceAsync(request.ServiceId, cancellationToken);
        await EnsurePaymentMethodAsync(request.MethodPaymentId, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var client = await clientService.UpsertForContractAsync(request.Client, cancellationToken);

        var now = DateTime.UtcNow;
        var contract = new Contract
        {
            ClientId = client.ClientId,
            ServiceId = request.ServiceId,
            MethodPaymentId = request.MethodPaymentId,
            StatusId = ContractStatusCodes.Active,
            StartDate = now,
            EndDate = now.AddMonths(BusinessLimits.ContractTermMonths)
        };

        db.Contracts.Add(contract);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        audit.Created(nameof(Contract), contract.ContractId, new { contract.ClientId, contract.ServiceId, contract.StatusId });
        return await GetByIdAsync(contract.ContractId, cancellationToken);
    }

    public async Task<ContractDto> ChangeServiceAsync(int id, ChangeServiceRequest request, CancellationToken cancellationToken)
    {
        await cashService.RequireOpenCashAsync(cancellationToken);
        await changeServiceValidator.ValidateAndThrowAsync(request, cancellationToken);

        var current = await FindOperableAsync(id, cancellationToken);
        if (current.ServiceId == request.ServiceId)
        {
            throw new BusinessRuleException("El nuevo servicio debe ser diferente al servicio actual.");
        }

        var currentSpeed = await db.Services.AsNoTracking().Where(s => s.ServiceId == current.ServiceId).Select(s => s.SpeedMbps).FirstAsync(cancellationToken);
        var newSpeed = await db.Services.AsNoTracking().Where(s => s.ServiceId == request.ServiceId).Select(s => (int?)s.SpeedMbps).FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Servicio no encontrado.");
        if (newSpeed == currentSpeed)
        {
            throw new BusinessRuleException("El cambio de servicio debe ser a un plan de mayor o menor velocidad.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // A service change never extends the commitment: the renewal inherits the original end_date.
        current.StatusId = ContractStatusCodes.Substituted;
        var renewal = new Contract
        {
            ClientId = current.ClientId,
            ServiceId = request.ServiceId,
            MethodPaymentId = current.MethodPaymentId,
            StatusId = ContractStatusCodes.Renewed,
            StartDate = DateTime.UtcNow,
            EndDate = current.EndDate,
            ParentContractId = current.ContractId
        };
        db.Contracts.Add(renewal);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        audit.Updated(nameof(Contract), current.ContractId, new { Status = ContractStatusCodes.Substituted });
        audit.Created(nameof(Contract), renewal.ContractId, new { renewal.ServiceId, renewal.StatusId, renewal.ParentContractId });
        return await GetByIdAsync(renewal.ContractId, cancellationToken);
    }

    public async Task<ContractDto> CancelAsync(int id, CancellationToken cancellationToken)
    {
        await cashService.RequireOpenCashAsync(cancellationToken);
        var contract = await FindOperableAsync(id, cancellationToken);

        contract.StatusId = ContractStatusCodes.Cancelled;
        contract.EndDate = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        audit.Updated(nameof(Contract), id, new { Status = ContractStatusCodes.Cancelled, contract.EndDate });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ContractDto> ChangePaymentMethodAsync(int id, ChangePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        await cashService.RequireOpenCashAsync(cancellationToken);
        await changePaymentValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsurePaymentMethodAsync(request.MethodPaymentId, cancellationToken);

        var contract = await FindOperableAsync(id, cancellationToken);
        if (contract.MethodPaymentId == request.MethodPaymentId)
        {
            throw new BusinessRuleException("La forma de pago seleccionada es la misma que la actual.");
        }

        contract.MethodPaymentId = request.MethodPaymentId;
        await db.SaveChangesAsync(cancellationToken);

        audit.Updated(nameof(Contract), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var contract = await db.Contracts.FirstOrDefaultAsync(c => c.ContractId == id, cancellationToken)
            ?? throw new NotFoundException("Contrato no encontrado.");
        if (ContractStatusCodes.Operable.Contains(contract.StatusId))
        {
            throw new BusinessRuleException("No se puede eliminar un contrato vigente; cancélelo primero.");
        }

        contract.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Contract), id);
    }

    private async Task<Contract> FindOperableAsync(int id, CancellationToken cancellationToken)
    {
        var contract = await db.Contracts.FirstOrDefaultAsync(c => c.ContractId == id, cancellationToken)
            ?? throw new NotFoundException("Contrato no encontrado.");

        if (!ContractStatusCodes.Operable.Contains(contract.StatusId))
        {
            throw new BusinessRuleException("Solo se pueden modificar contratos en estado vigente (VIG) o renovado (REN).");
        }

        return contract;
    }

    private async Task EnsureServiceAsync(int serviceId, CancellationToken cancellationToken)
    {
        if (!await db.Services.AnyAsync(s => s.ServiceId == serviceId, cancellationToken))
        {
            throw new NotFoundException("Servicio no encontrado.");
        }
    }

    private async Task EnsurePaymentMethodAsync(int methodId, CancellationToken cancellationToken)
    {
        if (!await db.PaymentMethods.AnyAsync(p => p.MethodPaymentId == methodId, cancellationToken))
        {
            throw new NotFoundException("Forma de pago no encontrada.");
        }
    }

    private static IQueryable<ContractDto> Project(IQueryable<Contract> contracts) => contracts.Select(c => new ContractDto(
        c.ContractId,
        c.StartDate,
        c.EndDate,
        c.ServiceId,
        c.Service.ServiceName,
        c.Service.SpeedMbps,
        c.Service.Price,
        c.StatusId,
        c.Status.Description,
        c.ClientId,
        c.Client.Name + " " + c.Client.Lastname,
        c.Client.Identification,
        c.MethodPaymentId,
        c.PaymentMethod.Description,
        c.ParentContractId,
        c.Payments.Sum(p => (decimal?)p.Amount) ?? 0));
}
