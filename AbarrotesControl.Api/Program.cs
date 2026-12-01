using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AbarrotesControl.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using AbarrotesControl.Core.QueryFilters;
using AbarrotesControl.Api.Filters;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using AbarrotesControl.Infrastructure.Mappings;
using AbarrotesControl.Infrastructure.Repositories;
using AbarrotesControl.Services.Interfaces;
using AbarrotesControl.Services.Services;
using AbarrotesControl.Services.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AbarrotesControl.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        #region "Configurar la BD MySql"
        var connectionString = builder.Configuration.GetConnectionString("ConnectionMySql");
        builder.Services.AddDbContext<AbarrotesControlContext>(options =>
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));
        #endregion

        builder.Services.AddHttpContextAccessor();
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

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    var version = context.Principal?.FindFirstValue("version");

                    if (!int.TryParse(id, out var userId) ||
                        !int.TryParse(version, out var sessionVersion) ||
                        !await context.HttpContext.RequestServices
                            .GetRequiredService<IAuthService>()
                            .ValidateSessionAsync(userId, sessionVersion))
                    {
                        context.Fail("Sesión inválida.");
                    }
                },

                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = 401;

                    await context.Response.WriteAsJsonAsync(
                        new AbarrotesControl.Core.CustomEntities.ErrorResponse
                        {
                            Status = 401,
                            Title = "Unauthorized",
                            Message = "Inicie sesión nuevamente.",
                            TraceId = context.HttpContext.TraceIdentifier
                        });
                },

                OnForbidden = async context =>
                {
                    context.Response.StatusCode = 403;

                    await context.Response.WriteAsJsonAsync(
                        new AbarrotesControl.Core.CustomEntities.ErrorResponse
                        {
                            Status = 403,
                            Title = "Forbidden",
                            Message = "No tiene permisos para esta operación.",
                            TraceId = context.HttpContext.TraceIdentifier
                        });
                }
            };
        });

        builder.Services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build());

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;

            options.AddPolicy("login", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "local",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1)
                    }));
        });

        builder.Services.AddTransient<IProductoService, ProductoService>();
        builder.Services.AddTransient<ICategoriaService, CategoriaService>();
        builder.Services.AddTransient<IProveedorService, ProveedorService>();
        builder.Services.AddTransient<IEntradaService, EntradaService>();
        builder.Services.AddTransient<IVentaService, VentaService>();
        builder.Services.AddTransient<IStockService, StockService>();

        builder.Services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        builder.Services.AddScoped<IProductoRepository, ProductoRepository>();
        builder.Services.AddScoped<IEntradaRepository, EntradaRepository>();
        builder.Services.AddScoped<IVentaRepository, VentaRepository>();
        builder.Services.AddScoped<IStockRepository, StockRepository>();

        builder.Services.AddControllers(options =>
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            options.Filters.Add<ModelStateValidationFilter>();
        })
        .AddJsonOptions(options =>
            options.JsonSerializerOptions.UnmappedMemberHandling =
                JsonUnmappedMemberHandling.Disallow)
        .ConfigureApiBehaviorOptions(options =>
        {
            options.SuppressModelStateInvalidFilter = true;
        });

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "AbarrotesControl",
                Version = "v1",
                Description = "CU-01 a CU-08. Historial inmutable. PATCH omite campos no enviados; solo fechaVencimiento admite null."
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                }] = Array.Empty<string>()
            });

            options.OperationFilter<AbarrotesControl.Api.Filters.ApiDocumentationFilter>();
            options.SchemaFilter<AbarrotesControl.Api.Filters.PatchSchemaFilter>();
        });

        builder.Services.AddAutoMapper(
            options => options.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"],
            typeof(ProductoProfile).Assembly);

        builder.Services.AddScoped<IValidator<CrearProductoDto>, CrearProductoDtoValidator>();
        builder.Services.AddScoped<IValidator<CrearEntradaDto>, CrearEntradaDtoValidator>();
        builder.Services.AddScoped<IValidator<CrearDetalleEntradaDto>, CrearDetalleEntradaDtoValidator>();
        builder.Services.AddScoped<IValidator<CrearVentaDto>, CrearVentaDtoValidator>();
        builder.Services.AddScoped<IValidator<CrearDetalleVentaDto>, CrearDetalleVentaDtoValidator>();

        builder.Services.AddScoped<IValidator<int>, IdParametroValidator>();
        builder.Services.AddScoped<IValidator<ProductoQueryFilter>, ProductoQueryFilterValidator>();
        builder.Services.AddScoped<IValidator<StockQueryFilter>, StockQueryFilterValidator>();
        builder.Services.AddScoped<IValidator<AlertaQueryFilter>, AlertaQueryFilterValidator>();
        builder.Services.AddScoped<IValidator<VentaQueryFilter>, VentaQueryFilterValidator>();

        var app = builder.Build();

        if (args.Contains("--crear-admin"))
        {
            using var scope = app.Services.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IUsuarioService>();

            service.CreateAsync(new CrearUsuarioDto
            {
                Nombre = builder.Configuration["Bootstrap:Nombre"] ?? "Administrador",
                Email = builder.Configuration["Bootstrap:Email"] ?? "",
                Password = builder.Configuration["Bootstrap:Password"] ?? "",
                Rol = "Administrador"
            }).GetAwaiter().GetResult();

            return;
        }

        app.UseMiddleware<ExceptionHandlingMiddleware>();

        app.UseStatusCodePages(async status =>
        {
            var response = status.HttpContext.Response;

            await response.WriteAsJsonAsync(
                new AbarrotesControl.Core.CustomEntities.ErrorResponse
                {
                    Status = response.StatusCode,
                    Title = "Solicitud rechazada",
                    Message = "La ruta, el método o la frecuencia de solicitudes no están permitidos.",
                    TraceId = status.HttpContext.TraceIdentifier
                });
        });

        // Swagger habilitado en desarrollo y opcionalmente en Azure.
        if (app.Environment.IsDevelopment() ||
            app.Configuration.GetValue<bool>("Swagger:Enabled"))
        {
            app.UseSwagger(options =>
                options.RouteTemplate = "openapi/{documentName}.json");

            app.UseSwaggerUI(options =>
                options.SwaggerEndpoint(
                    "/openapi/v1.json",
                    "AbarrotesControl v1"));
        }

        app.UseHttpsRedirection();
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapControllers();

        app.Run();
    }
}