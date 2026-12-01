using FluentValidation;
using Isp.Application.Common.Models;
using Isp.Application.Features.Clients;

namespace Isp.Application.Features.Contracts;

public sealed record ContractDto(
    int ContractId,
    DateTime StartDate,
    DateTime EndDate,
    int ServiceId,
    string ServiceName,
    int SpeedMbps,
    decimal Price,
    string StatusId,
    string StatusDescription,
    int ClientId,
    string ClientName,
    string ClientIdentification,
    int MethodPaymentId,
    string PaymentMethod,
    int? ParentContractId,
    decimal TotalPaid);

public sealed record ContractQuery : PagedQuery
{
    public int? ClientId { get; init; }
    public string? Identification { get; init; }
    public string? StatusId { get; init; }
}

public sealed record HireServiceRequest(SaveClientRequest Client, int ServiceId, int MethodPaymentId);

public sealed record ChangeServiceRequest(int ServiceId);

public sealed record ChangePaymentMethodRequest(int MethodPaymentId);

public sealed class HireServiceRequestValidator : AbstractValidator<HireServiceRequest>
{
    public HireServiceRequestValidator(IValidator<SaveClientRequest> clientValidator)
    {
        RuleFor(x => x.Client).NotNull().WithMessage("Los datos del cliente son obligatorios.")
            .SetValidator(clientValidator);
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("Debe seleccionar un servicio.");
        RuleFor(x => x.MethodPaymentId).GreaterThan(0).WithMessage("Debe seleccionar una forma de pago.");
    }
}

public sealed class ChangeServiceRequestValidator : AbstractValidator<ChangeServiceRequest>
{
    public ChangeServiceRequestValidator()
    {
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("Debe seleccionar un servicio.");
    }
}

public sealed class ChangePaymentMethodRequestValidator : AbstractValidator<ChangePaymentMethodRequest>
{
    public ChangePaymentMethodRequestValidator()
    {
        RuleFor(x => x.MethodPaymentId).GreaterThan(0).WithMessage("Debe seleccionar una forma de pago.");
    }
}
