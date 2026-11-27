using AbarrotesControl.Core.DTOs;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace AbarrotesControl.Api.Filters;

public class PatchSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(PatchProductoDto) && context.Type != typeof(PatchUsuarioDto)) return;
        foreach (var name in schema.Properties.Keys.ToArray())
            schema.Properties[name] = new OpenApiSchema {
                Type = name switch { "categoriaId" or "stockMinimo" => "integer", "precioVenta" => "number", "activo" => "boolean", _ => "string" },
                Format = name == "fechaVencimiento" ? "date" : name == "password" ? "password" : null,
                Nullable = name == "fechaVencimiento",
                Description = "Omitir para conservar el valor." + (name == "fechaVencimiento" ? " null elimina la fecha." : " No admite null.") };
        schema.Required.Clear();
    }
}
