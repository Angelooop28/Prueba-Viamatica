using FluentValidation;
using Isp.Application.Common.Validation;

namespace Isp.Application.Features.Auth;

public sealed record LoginRequest(string Username, string Password);

public sealed record UserProfileDto(int UserId, string Username, string Email, string Identification, string Role, string StatusId);

public sealed record LoginResponse(string Token, DateTime ExpiresAt, UserProfileDto User);

public sealed record RecoverPasswordRequest(string Username, string Identification, string Email, string NewPassword, string ConfirmPassword);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().WithMessage("El nombre de usuario es obligatorio.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}

public sealed class RecoverPasswordRequestValidator : AbstractValidator<RecoverPasswordRequest>
{
    public RecoverPasswordRequestValidator()
    {
        RuleFor(x => x.Username).NotEmpty().WithMessage("El nombre de usuario es obligatorio.");
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.NewPassword).ValidPassword();
        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("La confirmación no coincide con la nueva contraseña.");
    }
}
