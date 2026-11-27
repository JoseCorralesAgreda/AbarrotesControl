using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.CustomEntities;
namespace AbarrotesControl.Api.Filters;
public class ApiDocumentationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var (code, description) in new[] { ("400", "Solicitud inválida"), ("401", "Sin autenticación"),
            ("403", "Sin permisos"), ("404", "Recurso inexistente"), ("409", "Conflicto de negocio"), ("500", "Error interno") })
            operation.Responses[code] = new OpenApiResponse { Description = description, Content = new Dictionary<string, OpenApiMediaType> {
                ["application/json"] = new() { Schema = context.SchemaGenerator.GenerateSchema(typeof(ErrorResponse), context.SchemaRepository) } } };
        var method = context.ApiDescription.HttpMethod;
        var success = method == "DELETE" || context.MethodInfo.Name == "Logout" ? "204" : method == "POST" && context.MethodInfo.Name != "Login" ? "201" : "200";
        operation.Responses.Remove("200");
        operation.Responses.TryAdd(success, new OpenApiResponse { Description = success == "201" ? "Creado" : success == "204" ? "Sin contenido" : "Operación exitosa" });
        var controller = context.MethodInfo.DeclaringType?.Name;
        var dtoType = controller switch {
            "ProductosController" => typeof(ProductoDto), "UsuariosController" => typeof(UsuarioDto),
            "EntradasController" => typeof(EntradaDto), "VentasController" => typeof(VentaDto),
            "StockController" => typeof(StockDto), "AlertasController" => typeof(ResumenAlertasDto),
            "CategoriasController" => typeof(CategoriaDto), "ProveedoresController" => typeof(ProveedorDto),
            "AjustesController" => typeof(AjusteDto), "MovimientosController" => typeof(MovimientoDto),
            "AuthController" when context.MethodInfo.Name == "Login" => typeof(LoginRespuestaDto),
            "AuthController" => typeof(UsuarioDto), _ => null };
        if (dtoType is not null && success != "204") {
            if (context.MethodInfo.Name == "GetAll" && controller != "AlertasController")
                dtoType = (controller == "MovimientosController" ? typeof(PaginaDto<>) : typeof(List<>)).MakeGenericType(dtoType);
            operation.Responses[success].Content["application/json"] = new() {
                Schema = context.SchemaGenerator.GenerateSchema(typeof(ApiResponse<>).MakeGenericType(dtoType), context.SchemaRepository) };
        }
        if (operation.RequestBody?.Content.TryGetValue("application/json", out var body) == true)
        {
            var path = context.ApiDescription.RelativePath ?? "";
            if (path.Contains("productos"))
            {
                if (method == "PATCH")
                {
                    body.Example = new OpenApiObject { ["precioVenta"] = new OpenApiDouble(15.00) };
                }
                else
                {
                    var example = new OpenApiObject
                    {
                        ["nombre"] = new OpenApiString("Arroz 1 kg"),
                        ["categoriaId"] = new OpenApiInteger(1),
                        ["precioVenta"] = new OpenApiDouble(12.50),
                        ["stockMinimo"] = new OpenApiInteger(5),
                        ["fechaVencimiento"] = new OpenApiNull()
                    };
                    if (method == "PUT") example["activo"] = new OpenApiBoolean(true);
                    body.Example = example;
                }
            }
            if (path.Contains("auth/login")) body.Example = new OpenApiObject { ["email"] = new OpenApiString("usuario@tienda.local"), ["password"] = new OpenApiString("SU_CONTRASEÑA") };
            if (path.Contains("usuarios"))
            {
                if (method == "PATCH")
                {
                    body.Example = new OpenApiObject { ["rol"] = new OpenApiString("Almacen") };
                }
                else
                {
                    var exampleUser = new OpenApiObject { ["nombre"] = new OpenApiString("María Quispe"), ["email"] = new OpenApiString("maria@tienda.local"), ["rol"] = new OpenApiString("Vendedor") };
                    if (method == "POST") exampleUser["password"] = new OpenApiString("SU_CONTRASEÑA_SEGURA");
                    if (method == "PUT") exampleUser["activo"] = new OpenApiBoolean(true);
                    body.Example = exampleUser;
                }
            }
            if (path.Contains("ventas")) body.Example = new OpenApiObject { ["detalles"] = new OpenApiArray {
                new OpenApiObject { ["productoId"] = new OpenApiInteger(1), ["cantidad"] = new OpenApiInteger(2) } } };
            if (path.Contains("entradas")) body.Example = new OpenApiObject { ["proveedorId"] = new OpenApiInteger(1),
                ["fechaEntrada"] = new OpenApiString(DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd")), ["detalles"] = new OpenApiArray {
                new OpenApiObject { ["productoId"] = new OpenApiInteger(1), ["cantidad"] = new OpenApiInteger(10), ["costoUnitario"] = new OpenApiDouble(5) } } };
            if (path.Contains("ajustes")) body.Example = new OpenApiObject { ["productoId"] = new OpenApiInteger(1), ["tipo"] = new OpenApiString("ROTURA"), ["cantidad"] = new OpenApiInteger(-1), ["motivo"] = new OpenApiString("Envase roto") };
        }
    }
}
