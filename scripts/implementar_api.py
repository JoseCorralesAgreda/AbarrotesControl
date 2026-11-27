from pathlib import Path
def write(path, text):
    p=Path(path); p.parent.mkdir(parents=True,exist_ok=True); p.write_text(text.strip()+'\n',encoding='utf-8')
def replace(path, old, new):
    p=Path(path); text=p.read_text(encoding='utf-8-sig')
    if old not in text: raise ValueError(path+' '+old[:60])
    p.write_text(text.replace(old,new),encoding='utf-8')
core='AbarrotesControl.Core/'
infra='AbarrotesControl.Infrastructure/'
svc='AbarrotesControl.Services/'
api='AbarrotesControl.Api/'

replace(core+'Entities/Usuario.cs', '    public bool Activo', '    public int VersionSesion { get; set; }\n    public bool Activo')
replace(infra+'Data/Configurations/UsuarioConfiguration.cs','        builder.HasIndex(x => x.Email)', '        builder.Property(x => x.VersionSesion).HasColumnName("version_sesion");\n        builder.HasIndex(x => x.Email)')
replace(infra+'Repositories/UsuarioRepository.cs','        modificar(usuario);', '        modificar(usuario);\n        usuario.VersionSesion++;')
write(core+'Interfaces/ITokenService.cs','''
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
namespace AbarrotesControl.Core.Interfaces;
public interface ITokenService
{
    LoginRespuestaDto Create(Usuario usuario);
}
''')
write(svc+'Interfaces/IAuthService.cs','''
using AbarrotesControl.Core.DTOs;
namespace AbarrotesControl.Services.Interfaces;
public interface IAuthService
{
    Task<LoginRespuestaDto> LoginAsync(LoginDto dto);
    Task LogoutAsync();
    Task<bool> ValidateSessionAsync(int id, int version);
}
''')
write(svc+'Services/AuthService.cs','''
using System.Net;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
namespace AbarrotesControl.Services.Services;
public class AuthService(IUsuarioRepository usuarios, ITokenService tokens, IUsuarioActual actual) : IAuthService
{
    private static readonly string DummyHash = PasswordService.Hash(Guid.NewGuid().ToString());
    public async Task<LoginRespuestaDto> LoginAsync(LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Password) || dto.Password.Length > 128 || dto.Email.Length > 255)
            throw new BusinessException("Correo y contraseña válidos son obligatorios.");
        var usuario = await usuarios.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        var valido = PasswordService.Verify(dto.Password, usuario?.PasswordHash ?? DummyHash);
        if (usuario is null || !valido || !usuario.Activo)
            throw new BusinessException("Credenciales incorrectas o cuenta inactiva.", HttpStatusCode.Unauthorized);
        return tokens.Create(usuario);
    }
    public async Task LogoutAsync() => await usuarios.UpdateAsync(actual.Id, _ => { });
    public async Task<bool> ValidateSessionAsync(int id, int version)
    {
        var usuario = await usuarios.GetByIdAsync(id);
        return usuario is { Activo: true } && usuario.VersionSesion == version;
    }
}
''')
write(api+'Security/UsuarioActual.cs','''
using System.Net;
using System.Security.Claims;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
namespace AbarrotesControl.Api.Security;
public class UsuarioActual(IHttpContextAccessor accessor) : IUsuarioActual
{
    public int Id => int.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new BusinessException("Debe iniciar sesión.", HttpStatusCode.Unauthorized);
}
''')
write(api+'Security/JwtTokenService.cs','''
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Services;
using Microsoft.IdentityModel.Tokens;
namespace AbarrotesControl.Api.Security;
public class JwtTokenService(IConfiguration config) : ITokenService
{
    public LoginRespuestaDto Create(Usuario usuario)
    {
        var expires = DateTime.UtcNow.AddMinutes(config.GetValue("Jwt:Minutos", 60));
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Role, usuario.Rol), new Claim("version", usuario.VersionSesion.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) };
        var jwt = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            DateTime.UtcNow, expires, new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), expires, UsuarioService.Dto(usuario));
    }
}
''')
write(api+'Controllers/AuthController.cs','''
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/auth")]
public class AuthController(IAuthService auth, IUsuarioService usuarios, IUsuarioActual actual) : ControllerBase
{
    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginDto dto) => Ok(new ApiResponse<LoginRespuestaDto>(await auth.LoginAsync(dto)));
    [HttpPost("logout")]
    public async Task<IActionResult> Logout() { await auth.LogoutAsync(); return NoContent(); }
    [HttpGet("me")]
    public async Task<IActionResult> Me() => Ok(new ApiResponse<UsuarioDto>(await usuarios.GetByIdAsync(actual.Id)));
}
''')
write(api+'Controllers/UsuariosController.cs','''
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/usuarios"), Authorize(Roles = "Administrador")]
public class UsuariosController(IUsuarioService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(new ApiResponse<List<UsuarioDto>>(await service.GetAllAsync()));
    [HttpGet("{id:int}")] public async Task<IActionResult> GetById(int id) => Ok(new ApiResponse<UsuarioDto>(await service.GetByIdAsync(id)));
    [HttpPost] public async Task<IActionResult> Post(CrearUsuarioDto dto)
    {
        var usuario = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = usuario.Id }, new ApiResponse<UsuarioDto>(usuario));
    }
    [HttpPut("{id:int}")] public async Task<IActionResult> Put(int id, ActualizarUsuarioDto dto) => Ok(new ApiResponse<UsuarioDto>(await service.UpdateAsync(id, dto)));
    [HttpPatch("{id:int}")] public async Task<IActionResult> Patch(int id, PatchUsuarioDto dto) => Ok(new ApiResponse<UsuarioDto>(await service.PatchAsync(id, dto)));
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) { await service.DeleteAsync(id); return NoContent(); }
}
''')
write(api+'Controllers/AjustesController.cs','''
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/ajustes"), Authorize(Roles = "Almacen")]
public class AjustesController(IInventarioService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(new ApiResponse<List<AjusteDto>>(await service.GetAjustesAsync()));
    [HttpGet("{id:int}")] public async Task<IActionResult> GetById(int id) => Ok(new ApiResponse<AjusteDto>(await service.GetAjusteAsync(id)));
    [HttpPost] public async Task<IActionResult> Post(CrearAjusteDto dto)
    {
        var ajuste = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = ajuste.Id }, new ApiResponse<AjusteDto>(ajuste));
    }
}
''')
write(api+'Controllers/MovimientosController.cs','''
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/movimientos"), Authorize(Roles = "Administrador")]
public class MovimientosController(IInventarioService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll([FromQuery] MovimientoFiltro filtro) => Ok(new ApiResponse<PaginaDto<MovimientoDto>>(await service.GetMovimientosAsync(filtro)));
    [HttpGet("{id:int}")] public async Task<IActionResult> GetById(int id) => Ok(new ApiResponse<MovimientoDto>(await service.GetMovimientoAsync(id)));
}
''')
replace(api+'Controllers/ProductosController.cs', '    [HttpPost]', '    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]\n    [HttpPost]')
replace(api+'Controllers/ProductosController.cs','    [HttpGet]\n', '''    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, ActualizarProductoDto dto) =>
        Ok(new ApiResponse<ProductoDto>(mapper.Map<ProductoDto>(await service.UpdateAsync(id, dto))));
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(int id, PatchProductoDto dto) =>
        Ok(new ApiResponse<ProductoDto>(mapper.Map<ProductoDto>(await service.PatchAsync(id, dto))));
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) { await service.DeleteAsync(id); return NoContent(); }

    [HttpGet]
''')
replace(api+'Controllers/EntradasController.cs','[ApiController]', '[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador,Almacen")]\n[ApiController]')
replace(api+'Controllers/EntradasController.cs','    [HttpPost]', '    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Almacen")]\n    [HttpPost]')
replace(api+'Controllers/EntradasController.cs','    [HttpGet("{id:int}")]', '''    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(new ApiResponse<List<EntradaDto>>(mapper.Map<List<EntradaDto>>(await service.GetAllAsync())));
    [HttpGet("{id:int}")]''')
replace(api+'Controllers/VentasController.cs','[ApiController]', '[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador,Vendedor")]\n[ApiController]')
replace(api+'Controllers/VentasController.cs','IConfiguration configuration', 'AbarrotesControl.Core.Interfaces.IUsuarioActual usuarioActual')
replace(api+'Controllers/VentasController.cs','int.Parse(configuration["UsuarioSemillaId"] ?? "0")','usuarioActual.Id')
replace(api+'Controllers/VentasController.cs','    [HttpPost]', '    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Vendedor")]\n    [HttpPost]')
replace(api+'Controllers/ProveedoresController.cs','[ApiController]', '[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador,Almacen")]\n[ApiController]')

replace(api+'Program.cs','using AbarrotesControl.Core.QueryFilters;', '''using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AbarrotesControl.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using AbarrotesControl.Core.QueryFilters;''')
replace(api+'Program.cs','ServerVersion.AutoDetect(connectionString)', 'new MySqlServerVersion(new Version(8, 0, 36))')
replace(api+'Program.cs','        builder.Services.AddTransient<IProductoService', '''        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();
        builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        builder.Services.AddScoped<IUsuarioService, UsuarioService>();
        builder.Services.AddScoped<IInventarioRepository, InventarioRepository>();
        builder.Services.AddScoped<IInventarioService, InventarioService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<ITokenService, JwtTokenService>();
        var key = builder.Configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
            throw new InvalidOperationException("Configure Jwt:Key con al menos 32 bytes mediante secretos o variables de entorno.");
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => {
            options.TokenValidationParameters = new TokenValidationParameters {
                ValidateIssuer = true, ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidateAudience = true, ValidAudience = builder.Configuration["Jwt:Audience"],
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero, ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256] };
            options.Events = new JwtBearerEvents {
                OnTokenValidated = async context => {
                    var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    var version = context.Principal?.FindFirstValue("version");
                    if (!int.TryParse(id, out var userId) || !int.TryParse(version, out var sessionVersion) ||
                        !await context.HttpContext.RequestServices.GetRequiredService<IAuthService>().ValidateSessionAsync(userId, sessionVersion))
                        context.Fail("Sesión inválida.");
                },
                OnChallenge = async context => { context.HandleResponse(); context.Response.StatusCode = 401;
                    await context.Response.WriteAsJsonAsync(new AbarrotesControl.Core.CustomEntities.ErrorResponse {
                        Status = 401, Title = "Unauthorized", Message = "Inicie sesión nuevamente.", TraceId = context.HttpContext.TraceIdentifier }); },
                OnForbidden = async context => { context.Response.StatusCode = 403;
                    await context.Response.WriteAsJsonAsync(new AbarrotesControl.Core.CustomEntities.ErrorResponse {
                        Status = 403, Title = "Forbidden", Message = "No tiene permisos para esta operación.", TraceId = context.HttpContext.TraceIdentifier }); }
            };
        });
        builder.Services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        builder.Services.AddRateLimiter(options => {
            options.RejectionStatusCode = 429;
            options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
        });
        builder.Services.AddTransient<IProductoService''')
replace(api+'Program.cs','        }).ConfigureApiBehaviorOptions', '''        }).AddJsonOptions(options => options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)
        .ConfigureApiBehaviorOptions''')
replace(api+'Program.cs','        builder.Services.AddOpenApi();', '''        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "AbarrotesControl", Version = "v1", Description = "CU-01 a CU-08. Historial inmutable. PATCH omite campos no enviados; solo fechaVencimiento admite null." });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>() });
            options.OperationFilter<AbarrotesControl.Api.Filters.ApiDocumentationFilter>();
        });''')
replace(api+'Program.cs','            app.MapOpenApi();','''            app.UseSwagger(options => options.RouteTemplate = "openapi/{documentName}.json");
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "AbarrotesControl v1"));''')
replace(api+'Program.cs','        app.UseAuthorization();','        app.UseAuthentication();\n        app.UseAuthorization();\n        app.UseRateLimiter();')
replace(api+'Program.cs','        var app = builder.Build();','''        var app = builder.Build();
        if (args.Contains("--crear-admin"))
        {
            using var scope = app.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IUsuarioService>();
            service.CreateAsync(new CrearUsuarioDto {
                Nombre = builder.Configuration["Bootstrap:Nombre"] ?? "Administrador",
                Email = builder.Configuration["Bootstrap:Email"] ?? "",
                Password = builder.Configuration["Bootstrap:Password"] ?? "", Rol = "Administrador"
            }).GetAwaiter().GetResult();
            return;
        }''')
replace(api+'AbarrotesControl.Api.csproj','    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.13" />\n','')
write(api+'Filters/ApiDocumentationFilter.cs','''
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace AbarrotesControl.Api.Filters;
public class ApiDocumentationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var (code, description) in new[] { ("400", "Solicitud inválida"), ("401", "Sin autenticación"),
            ("403", "Sin permisos"), ("404", "Recurso inexistente"), ("409", "Conflicto de negocio"), ("500", "Error interno") })
            operation.Responses.TryAdd(code, new OpenApiResponse { Description = description });
        var method = context.ApiDescription.HttpMethod;
        var success = method == "DELETE" || context.MethodInfo.Name == "Logout" ? "204" : method == "POST" && context.MethodInfo.Name != "Login" ? "201" : "200";
        operation.Responses.Remove("200");
        operation.Responses.TryAdd(success, new OpenApiResponse { Description = success == "201" ? "Creado" : success == "204" ? "Sin contenido" : "Operación exitosa" });
        if (operation.RequestBody?.Content.TryGetValue("application/json", out var body) == true)
        {
            var path = context.ApiDescription.RelativePath ?? "";
            if (path.Contains("productos")) body.Example = new OpenApiObject {
                ["nombre"] = new OpenApiString("Arroz 1 kg"), ["categoriaId"] = new OpenApiInteger(1),
                ["precioVenta"] = new OpenApiDouble(12.50), ["stockMinimo"] = new OpenApiInteger(5),
                ["fechaVencimiento"] = new OpenApiNull() };
            if (path.Contains("productos") && method == "PUT" && body.Example is OpenApiObject example) example["activo"] = new OpenApiBoolean(true);
        }
    }
}
''')
replace(api+'Filters/ExceptionHandlingMiddleware.cs','                case BusinessException bizEx:', '''                case Microsoft.EntityFrameworkCore.DbUpdateException db when db.InnerException is MySqlConnector.MySqlException { Number: 1062 }:
                    code = HttpStatusCode.Conflict; message = "Ya existe un registro con ese nombre o correo."; break;
                case MySqlConnector.MySqlException mysql when mysql.Number is 1213 or 1205:
                    code = HttpStatusCode.Conflict; message = "Conflicto concurrente. Actualice los datos e intente nuevamente."; break;
                case BusinessException bizEx:''')

# Conservar la configuración previa local sin publicar secretos.
import json
p=Path(api+'appsettings.json'); settings=json.loads(p.read_text(encoding='utf-8-sig'))
backup=Path(api+'appsettings.implementacion.backup-local')
if not backup.exists(): backup.write_text(p.read_text(encoding='utf-8-sig'),encoding='utf-8')
settings['ConnectionStrings']={'ConnectionMySql':''}
settings.pop('UsuarioSemillaId',None)
settings['Jwt']={'Issuer':'AbarrotesControl','Audience':'AbarrotesControl.Web','Minutos':60}
write(str(p), json.dumps(settings,ensure_ascii=False,indent=2))
