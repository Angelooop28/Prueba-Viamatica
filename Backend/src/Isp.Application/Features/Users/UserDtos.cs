using FluentValidation;
using Isp.Application.Common.Models;
using Isp.Application.Common.Validation;
using Isp.Domain.Constants;

namespace Isp.Application.Features.Users;

public sealed record UserDto(
    int UserId,
    string Username,
    string Email,
    string Identification,
    string Role,
    string StatusId,
    string StatusDescription,
    int FailedAttempts,
    bool IsSessionActive,
    DateTime CreationDate,
    string? CreatedBy,
    string? ApprovedBy,
    DateTime? DateApproval,
    IReadOnlyList<string> Cashes);

public sealed record UserQuery : PagedQuery
{
    public string? Search { get; init; }
    public string? Role { get; init; }
    public string? StatusId { get; init; }
}

public sealed record CreateUserRequest(string Username, string Email, string Identification, string Password, string Role);

public sealed record UpdateUserRequest(string Email, string Identification, string Role, string? Password);

public sealed record ChangeUserStatusRequest(string StatusId);

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username).ValidUsername();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Password).ValidPassword();
        RuleFor(x => x.Role)
            .Must(r => r is RoleNames.Gestor or RoleNames.Cajero)
            .WithMessage("El rol debe ser GESTOR o CAJERO.");
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Role)
            .Must(r => r is RoleNames.Gestor or RoleNames.Cajero)
            .WithMessage("El rol debe ser GESTOR o CAJERO.");
        RuleFor(x => x.Password!).ValidPassword().When(x => !string.IsNullOrEmpty(x.Password));
    }
}

public sealed class ChangeUserStatusRequestValidator : AbstractValidator<ChangeUserStatusRequest>
{
    public ChangeUserStatusRequestValidator()
    {
        RuleFor(x => x.StatusId)
            .Must(s => s is UserStatusCodes.Active or UserStatusCodes.Inactive or UserStatusCodes.Blocked)
            .WithMessage("El estado debe ser ACT, INA o BLO.");
    }
}
