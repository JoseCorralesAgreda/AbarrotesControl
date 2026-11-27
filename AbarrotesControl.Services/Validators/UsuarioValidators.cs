using AbarrotesControl.Core.DTOs;
using FluentValidation;
namespace AbarrotesControl.Services.Validators;
public class ActualizarUsuarioDtoValidator : AbstractValidator<ActualizarUsuarioDto>
{
    public ActualizarUsuarioDtoValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Rol).Must(x => x is "Administrador" or "Almacen" or "Vendedor").WithMessage("Rol inválido.");
    }
}
public class PasswordValidator : AbstractValidator<string>
{
    public PasswordValidator()
    {
        RuleFor(x => x).NotEmpty().MinimumLength(12).MaximumLength(128)
            .Matches("[A-Z]").Matches("[a-z]").Matches("[0-9]").Matches("[^a-zA-Z0-9]")
            .WithMessage("Use de 12 a 128 caracteres, mayúscula, minúscula, número y símbolo.");
    }
}
