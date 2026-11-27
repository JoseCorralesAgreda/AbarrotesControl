using AbarrotesControl.Core.Exceptions;
using FluentValidation;

namespace AbarrotesControl.Api.Filters;

public static class RequestValidation
{
    public static async Task EnsureValidAsync<T>(IValidator<T> validator, T value)
    {
        var validation = await validator.ValidateAsync(value);
        if (!validation.IsValid)
            throw new BusinessException("Error de validación", details:
                validation.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
    }
}
