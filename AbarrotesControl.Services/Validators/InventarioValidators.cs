using AbarrotesControl.Core.DTOs;
using FluentValidation;
namespace AbarrotesControl.Services.Validators;
public class CrearAjusteDtoValidator : AbstractValidator<CrearAjusteDto>
{
    public CrearAjusteDtoValidator()
    {
        RuleFor(x => x.ProductoId).GreaterThan(0);
        RuleFor(x => x.Tipo).Must(x => x is "PERDIDA" or "ROTURA" or "VENCIMIENTO" or "CORRECCION");
        RuleFor(x => x.Cantidad).NotEqual(0);
        RuleFor(x => x.Cantidad).LessThan(0).When(x => x.Tipo != "CORRECCION")
            .WithMessage("Las bajas requieren una cantidad negativa.");
        RuleFor(x => x.Motivo).NotEmpty().MaximumLength(255);
    }
}
public class MovimientoFiltroValidator : AbstractValidator<MovimientoFiltro>
{
    public MovimientoFiltroValidator()
    {
        RuleFor(x => x.ProductoId).GreaterThan(0).When(x => x.ProductoId.HasValue);
        RuleFor(x => x.UsuarioId).GreaterThan(0).When(x => x.UsuarioId.HasValue);
        RuleFor(x => x.Tipo).Must(x => x is null or "ENTRADA" or "VENTA" or "AJUSTE");
        RuleFor(x => x.Pagina).InclusiveBetween(1, 1000000);
        RuleFor(x => x.Tamano).InclusiveBetween(1, 100);
        RuleFor(x => x).Must(x => !x.Desde.HasValue || !x.Hasta.HasValue || x.Desde <= x.Hasta)
            .WithMessage("Desde debe ser anterior o igual a Hasta.");
    }
}
