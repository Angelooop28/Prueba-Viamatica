using FluentValidation;
using Isp.Application.Common.Models;
using Isp.Application.Common.Validation;

namespace Isp.Application.Features.Clients;

public sealed record ClientDto(
    int ClientId,
    string Name,
    string Lastname,
    string Identification,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress,
    bool IsActive,
    int ActiveContracts);

public sealed record ClientQuery : PagedQuery
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}

public sealed record SaveClientRequest(
    string Name,
    string Lastname,
    string Identification,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress);

public sealed record ChangeClientStatusRequest(bool IsActive);

public sealed class SaveClientRequestValidator : AbstractValidator<SaveClientRequest>
{
    public SaveClientRequestValidator()
    {
        RuleFor(x => x.Name).ValidPersonName("nombre");
        RuleFor(x => x.Lastname).ValidPersonName("apellido");
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.Address).ValidAddress("dirección");
        RuleFor(x => x.ReferenceAddress).ValidAddress("referencia de dirección");
    }
}
