using FluentValidation;

namespace Isp.Application.Common.Validation;

public static class ValidationRules
{
    public const string UsernamePattern = "^(?=.*[A-Za-z])(?=.*\\d)[A-Za-z\\d]{8,20}$";
    public const string PasswordPattern = "^(?=.*[A-Z])(?=.*\\d).{8,30}$";
    public const string IdentificationPattern = "^\\d{10,13}$";
    public const string PhonePattern = "^09\\d{8,13}$";
    public const string NamePattern = "^[A-Za-zÁÉÍÓÚáéíóúÑñÜü ]+$";

    public static IRuleBuilderOptions<T, string> ValidUsername<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .Length(8, 20).WithMessage("El nombre de usuario debe tener entre 8 y 20 caracteres.")
            .Matches(UsernamePattern).WithMessage("El nombre de usuario solo admite letras y números, y debe contener al menos un número.");

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .Length(8, 30).WithMessage("La contraseña debe tener entre 8 y 30 caracteres.")
            .Matches(PasswordPattern).WithMessage("La contraseña debe contener al menos una letra mayúscula y un número.");

    public static IRuleBuilderOptions<T, string> ValidIdentification<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La identificación es obligatoria.")
            .Matches(IdentificationPattern).WithMessage("La identificación debe contener entre 10 y 13 dígitos numéricos.");

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .MaximumLength(150).WithMessage("El correo electrónico no puede superar 150 caracteres.")
            .EmailAddress().WithMessage("El correo electrónico no tiene un formato válido.");

    public static IRuleBuilderOptions<T, string> ValidPhone<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El teléfono es obligatorio.")
            .Matches(PhonePattern).WithMessage("El teléfono debe contener solo números, mínimo 10 dígitos e iniciar con 09.");

    public static IRuleBuilderOptions<T, string> ValidAddress<T>(this IRuleBuilderInitial<T, string> rule, string fieldName) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage($"La {fieldName} es obligatoria.")
            .Length(20, 100).WithMessage($"La {fieldName} debe tener entre 20 y 100 caracteres.");

    public static IRuleBuilderOptions<T, string> ValidPersonName<T>(this IRuleBuilderInitial<T, string> rule, string fieldName) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage($"El {fieldName} es obligatorio.")
            .Length(2, 100).WithMessage($"El {fieldName} debe tener entre 2 y 100 caracteres.")
            .Matches(NamePattern).WithMessage($"El {fieldName} solo admite letras y espacios.");
}

public static class ValidatorExtensions
{
    public static async Task<IReadOnlyList<string>> CollectErrorsAsync<T>(
        this IValidator<T> validator, T instance, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        return result.Errors
            .GroupBy(e => e.PropertyName)
            .Select(g => g.First().ErrorMessage)
            .ToList();
    }
}
