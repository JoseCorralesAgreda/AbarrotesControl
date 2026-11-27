from pathlib import Path

def write(path, text):
    p = Path(path)
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(text.strip() + '\n', encoding='utf-8')

def replace(path, old, new):
    p = Path(path)
    text = p.read_text(encoding='utf-8-sig')
    if old not in text:
        raise ValueError(f'No encontrado en {path}: {old[:80]}')
    p.write_text(text.replace(old, new), encoding='utf-8')

core='AbarrotesControl.Core/'
infra='AbarrotesControl.Infrastructure/'
svc='AbarrotesControl.Services/'
api='AbarrotesControl.Api/'

write(core+'DTOs/UsuarioDtos.cs', '''
using System.Text.Json;
using System.Text.Json.Serialization;
namespace AbarrotesControl.Core.DTOs;
public record UsuarioDto(int Id, string Nombre, string Email, string Rol, bool Activo);
public class CrearUsuarioDto
{
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string Rol { get; set; } = "";
    public string Password { get; set; } = "";
}
public class ActualizarUsuarioDto
{
    [JsonRequired] public string Nombre { get; set; } = "";
    [JsonRequired] public string Email { get; set; } = "";
    [JsonRequired] public string Rol { get; set; } = "";
    [JsonRequired] public bool Activo { get; set; }
}
public class PatchUsuarioDto
{
    public JsonElement Nombre { get; set; }
    public JsonElement Email { get; set; }
    public JsonElement Rol { get; set; }
    public JsonElement Activo { get; set; }
    public JsonElement Password { get; set; }
}
public record LoginDto(string Email, string Password);
public record LoginRespuestaDto(string Token, DateTime Expira, UsuarioDto Usuario);
''')
write(core+'Interfaces/IUsuarioRepository.cs','''
using AbarrotesControl.Core.Entities;
namespace AbarrotesControl.Core.Interfaces;
public interface IUsuarioRepository
{
    Task<List<Usuario>> GetAllAsync();
    Task<Usuario?> GetByIdAsync(int id);
    Task<Usuario?> GetByEmailAsync(string email);
    Task<Usuario> InsertAsync(Usuario usuario);
    Task<Usuario> UpdateAsync(int id, Action<Usuario> modificar);
}
''')
write(infra+'Repositories/UsuarioRepository.cs','''
using System.Net;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace AbarrotesControl.Infrastructure.Repositories;
public class UsuarioRepository(AbarrotesControlContext context) : IUsuarioRepository
{
    public Task<List<Usuario>> GetAllAsync() => context.Usuarios.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    public Task<Usuario?> GetByIdAsync(int id) => context.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    public Task<Usuario?> GetByEmailAsync(string email) => context.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Email == email);
    public async Task<Usuario> InsertAsync(Usuario usuario)
    {
        context.Usuarios.Add(usuario);
        await context.SaveChangesAsync();
        return usuario;
    }
    public async Task<Usuario> UpdateAsync(int id, Action<Usuario> modificar)
    {
        await using var tx = await context.Database.BeginTransactionAsync();
        // Bloqueo estable de usuarios: dos administradores no pueden desactivarse mutuamente.
        var usuarios = await context.Usuarios.FromSqlRaw("SELECT * FROM usuarios ORDER BY id FOR UPDATE").ToListAsync();
        var usuario = usuarios.SingleOrDefault(x => x.Id == id)
            ?? throw new BusinessException("Usuario inexistente.", HttpStatusCode.NotFound);
        var eraAdministrador = usuario.Activo && usuario.Rol == "Administrador";
        modificar(usuario);
        if (eraAdministrador && !usuarios.Any(x => x.Activo && x.Rol == "Administrador"))
            throw new BusinessException("Debe permanecer al menos un administrador activo.", HttpStatusCode.Conflict);
        if (usuarios.Any(x => x.Id != id && string.Equals(x.Email, usuario.Email, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessException("El correo ya está registrado.", HttpStatusCode.Conflict);
        await context.SaveChangesAsync();
        await tx.CommitAsync();
        return usuario;
    }
}
''')
write(svc+'Services/PasswordService.cs','''
using System.Security.Cryptography;
namespace AbarrotesControl.Services.Services;
public static class PasswordService
{
    private const int Iterations = 600000;
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2-SHA256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
    public static bool Verify(string password, string stored)
    {
        try
        {
            var parts = stored.Split('$');
            if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256" ||
                !int.TryParse(parts[1], out var iterations) || iterations < 100000 || iterations > 2000000) return false;
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            return CryptographicOperations.FixedTimeEquals(expected,
                Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32));
        }
        catch (FormatException) { return false; }
    }
}
''')
write(svc+'Validators/UsuarioValidators.cs','''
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
''')
write(svc+'Interfaces/IUsuarioService.cs','''
using AbarrotesControl.Core.DTOs;
namespace AbarrotesControl.Services.Interfaces;
public interface IUsuarioService
{
    Task<List<UsuarioDto>> GetAllAsync();
    Task<UsuarioDto> GetByIdAsync(int id);
    Task<UsuarioDto> CreateAsync(CrearUsuarioDto dto);
    Task<UsuarioDto> UpdateAsync(int id, ActualizarUsuarioDto dto);
    Task<UsuarioDto> PatchAsync(int id, PatchUsuarioDto dto);
    Task DeleteAsync(int id);
}
''')
write(svc+'Services/UsuarioService.cs','''
using System.Net;
using System.Text.Json;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
using AbarrotesControl.Services.Validators;
using FluentValidation;
namespace AbarrotesControl.Services.Services;
public class UsuarioService(IUsuarioRepository repository) : IUsuarioService
{
    public static UsuarioDto Dto(Usuario u) => new(u.Id, u.Nombre, u.Email, u.Rol, u.Activo);
    public async Task<List<UsuarioDto>> GetAllAsync() => (await repository.GetAllAsync()).Select(Dto).ToList();
    public async Task<UsuarioDto> GetByIdAsync(int id) => Dto(await repository.GetByIdAsync(id)
        ?? throw new BusinessException("Usuario inexistente.", HttpStatusCode.NotFound));
    public async Task<UsuarioDto> CreateAsync(CrearUsuarioDto dto)
    {
        var editable = new ActualizarUsuarioDto { Nombre = dto.Nombre, Email = dto.Email, Rol = dto.Rol, Activo = true };
        Validate(editable);
        new PasswordValidator().ValidateAndThrow(dto.Password);
        if (await repository.GetByEmailAsync(editable.Email) is not null)
            throw new BusinessException("El correo ya está registrado.", HttpStatusCode.Conflict);
        return Dto(await repository.InsertAsync(new Usuario { Nombre = editable.Nombre, Email = editable.Email,
            Rol = editable.Rol, Activo = true, PasswordHash = PasswordService.Hash(dto.Password) }));
    }
    private static void Validate(ActualizarUsuarioDto dto)
    {
        dto.Nombre = dto.Nombre?.Trim()!;
        dto.Email = dto.Email?.Trim().ToLowerInvariant()!;
        new ActualizarUsuarioDtoValidator().ValidateAndThrow(dto);
    }
    public async Task<UsuarioDto> UpdateAsync(int id, ActualizarUsuarioDto dto)
    {
        Validate(dto);
        return Dto(await repository.UpdateAsync(id, u => {
            u.Nombre = dto.Nombre; u.Email = dto.Email; u.Rol = dto.Rol; u.Activo = dto.Activo;
        }));
    }
    public async Task<UsuarioDto> PatchAsync(int id, PatchUsuarioDto dto)
    {
        string? hash = null;
        if (dto.Password.ValueKind != JsonValueKind.Undefined)
        {
            var password = PatchFields.Value(dto.Password, "", "password");
            new PasswordValidator().ValidateAndThrow(password);
            hash = PasswordService.Hash(password);
        }
        return Dto(await repository.UpdateAsync(id, u => {
            var editable = new ActualizarUsuarioDto {
                Nombre = PatchFields.Value(dto.Nombre, u.Nombre, "nombre"),
                Email = PatchFields.Value(dto.Email, u.Email, "email"),
                Rol = PatchFields.Value(dto.Rol, u.Rol, "rol"),
                Activo = PatchFields.Value(dto.Activo, u.Activo, "activo") };
            Validate(editable);
            u.Nombre = editable.Nombre; u.Email = editable.Email; u.Rol = editable.Rol; u.Activo = editable.Activo;
            if (hash is not null) u.PasswordHash = hash;
        }));
    }
    public async Task DeleteAsync(int id) => await repository.UpdateAsync(id, u => u.Activo = false);
}
''')

replace(svc+'Services/ProductoService.cs', 'IConfiguration configuration', 'IUsuarioActual usuarioActual')
replace(svc+'Services/ProductoService.cs', 'int.Parse(configuration["UsuarioSemillaId"] ?? "0")', 'usuarioActual.Id')
replace(svc+'Services/EntradaService.cs', 'IConfiguration configuration', 'IUsuarioActual usuarioActual')
replace(svc+'Services/EntradaService.cs', 'int.Parse(configuration["UsuarioSemillaId"] ?? "0")', 'usuarioActual.Id')
replace(svc+'Interfaces/IProductoService.cs','    Task<Producto> InsertAsync', '''    Task<Producto> UpdateAsync(int id, AbarrotesControl.Core.DTOs.ActualizarProductoDto dto);
    Task<Producto> PatchAsync(int id, AbarrotesControl.Core.DTOs.PatchProductoDto dto);
    Task DeleteAsync(int id);
    Task<Producto> InsertAsync''')
replace(core+'Interfaces/IProductoRepository.cs','    Task<Producto> InsertAsync', '''    Task<Producto> EditAsync(int id, Action<Producto> modificar);
    Task<Producto> InsertAsync''')
replace(infra+'Repositories/ProductoRepository.cs','    public Task<bool> ExisteNombreAsync', '''    public async Task<Producto> EditAsync(int id, Action<Producto> modificar)
    {
        await using var tx = await context.Database.BeginTransactionAsync();
        var producto = (await context.Productos.FromSqlInterpolated($"SELECT * FROM productos WHERE id = {id} FOR UPDATE").ToListAsync()).SingleOrDefault()
            ?? throw new AbarrotesControl.Core.Exceptions.BusinessException("Producto inexistente.", System.Net.HttpStatusCode.NotFound);
        modificar(producto);
        await context.SaveChangesAsync();
        await tx.CommitAsync();
        return (await GetByIdAsync(id))!;
    }

    public Task<bool> ExisteNombreAsync''')
replace(svc+'Services/ProductoService.cs','    public async Task<Producto> InsertAsync', '''    public async Task<Producto> UpdateAsync(int id, AbarrotesControl.Core.DTOs.ActualizarProductoDto dto)
    {
        if (await categorias.GetById(dto.CategoriaId) is null)
            throw new BusinessException("Categoría inexistente.", HttpStatusCode.NotFound);
        return await productos.EditAsync(id, p => Apply(p, dto));
    }
    public async Task<Producto> PatchAsync(int id, AbarrotesControl.Core.DTOs.PatchProductoDto dto)
    {
        if (dto.CategoriaId.ValueKind != System.Text.Json.JsonValueKind.Undefined &&
            await categorias.GetById(PatchFields.Value(dto.CategoriaId, 0, "categoriaId")) is null)
            throw new BusinessException("Categoría inexistente.", HttpStatusCode.NotFound);
        return await productos.EditAsync(id, p => Apply(p, new() {
            Nombre = PatchFields.Value(dto.Nombre, p.Nombre, "nombre"),
            CategoriaId = PatchFields.Value(dto.CategoriaId, p.CategoriaId, "categoriaId"),
            PrecioVenta = PatchFields.Value(dto.PrecioVenta, p.PrecioVenta, "precioVenta"),
            StockMinimo = PatchFields.Value(dto.StockMinimo, p.StockMinimo, "stockMinimo"),
            FechaVencimiento = PatchFields.Value(dto.FechaVencimiento, p.FechaVencimiento, "fechaVencimiento", true),
            Activo = PatchFields.Value(dto.Activo, p.Activo, "activo")
        }, dto.FechaVencimiento.ValueKind != System.Text.Json.JsonValueKind.Undefined));
    }
    private static void Apply(Producto p, AbarrotesControl.Core.DTOs.ActualizarProductoDto dto, bool validarFecha = true)
    {
        var validator = new AbarrotesControl.Services.Validators.CrearProductoDtoValidator();
        FluentValidation.DefaultValidatorExtensions.ValidateAndThrow(validator, new AbarrotesControl.Core.DTOs.CrearProductoDto {
            Nombre = dto.Nombre, CategoriaId = dto.CategoriaId, PrecioVenta = dto.PrecioVenta,
            StockMinimo = dto.StockMinimo, FechaVencimiento = validarFecha ? dto.FechaVencimiento : null });
        p.Nombre = dto.Nombre.Trim(); p.CategoriaId = dto.CategoriaId; p.PrecioVenta = dto.PrecioVenta;
        p.StockMinimo = dto.StockMinimo; p.FechaVencimiento = dto.FechaVencimiento; p.Activo = dto.Activo;
    }
    public async Task DeleteAsync(int id) => await productos.EditAsync(id, p => p.Activo = false);

    public async Task<Producto> InsertAsync''')
for path in [svc+'Interfaces/IEntradaService.cs', core+'Interfaces/IEntradaRepository.cs']:
    replace(path,'    Task<EntradaMercaderia', '    Task<List<EntradaMercaderia>> GetAllAsync();\n    Task<EntradaMercaderia', ) if False else None
    p=Path(path); t=p.read_text(); t=t.replace('{\n','{\n    Task<List<EntradaMercaderia>> GetAllAsync();\n',1); p.write_text(t,encoding='utf-8')
replace(svc+'Services/EntradaService.cs', '    public async Task<EntradaMercaderia> GetByIdAsync', '    public Task<List<EntradaMercaderia>> GetAllAsync() => entradas.GetAllAsync();\n\n    public async Task<EntradaMercaderia> GetByIdAsync')
replace(infra+'Repositories/EntradaRepository.cs','    public Task<EntradaMercaderia?> GetByIdAsync','''    public Task<List<EntradaMercaderia>> GetAllAsync() => context.EntradasMercaderia.AsNoTracking()
        .Include(x => x.Proveedor).Include(x => x.Detalles).ThenInclude(x => x.Producto)
        .OrderByDescending(x => x.Id).Take(100).ToListAsync();
    public Task<EntradaMercaderia?> GetByIdAsync''')

# Revalidar precio, vencimiento y disponibilidad bajo el mismo bloqueo que descuenta stock.
replace(infra+'Repositories/VentaRepository.cs','            context.Ventas.Add(venta);','''            var hoy = DateOnly.FromDateTime(DateTime.Today);
            foreach (var detalle in venta.Detalles.OrderBy(x => x.ProductoId))
            {
                var producto = (await context.Productos.FromSqlInterpolated($"SELECT * FROM productos WHERE id = {detalle.ProductoId} FOR UPDATE").AsNoTracking().ToListAsync()).SingleOrDefault();
                if (producto is null || !producto.Activo)
                    throw new BusinessException("Producto inexistente o inactivo.", HttpStatusCode.NotFound);
                if (producto.FechaVencimiento < hoy || producto.StockActual < detalle.Cantidad)
                    throw new BusinessException("Producto vencido o stock insuficiente.", HttpStatusCode.Conflict);
                detalle.PrecioUnitario = producto.PrecioVenta;
                detalle.Subtotal = detalle.Cantidad * producto.PrecioVenta;
                if (detalle.Subtotal > 9999999999.99m)
                    throw new BusinessException("El subtotal supera el importe permitido.");
            }
            venta.Total = venta.Detalles.Sum(x => x.Subtotal);
            if (venta.Total > 9999999999.99m) throw new BusinessException("El total supera el importe permitido.");
            context.Ventas.Add(venta);''')
replace(infra+'Repositories/EntradaRepository.cs','x.Id == detalle.ProductoId && x.Activo)', 'x.Id == detalle.ProductoId && x.Activo && x.StockActual <= int.MaxValue - detalle.Cantidad)')

write(core+'DTOs/InventarioDtos.cs','''
namespace AbarrotesControl.Core.DTOs;
public record CrearAjusteDto(int ProductoId, string Tipo, int Cantidad, string Motivo);
public record AjusteDto(int Id, int ProductoId, string Producto, int UsuarioId, string Usuario,
    string Tipo, int Cantidad, string Motivo, DateTime FechaAjuste, int? StockResultante);
public record MovimientoDto(int Id, int ProductoId, string Producto, int UsuarioId, string Usuario,
    string Tipo, int Cantidad, int StockResultante, int? ReferenciaId, DateTime FechaMovimiento);
public record PaginaDto<T>(List<T> Items, int Total, int Pagina, int Tamano);
public class MovimientoFiltro
{
    public int? ProductoId { get; set; }
    public int? UsuarioId { get; set; }
    public string? Tipo { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool Ascendente { get; set; }
    public int Pagina { get; set; } = 1;
    public int Tamano { get; set; } = 25;
}
''')
write(core+'Interfaces/IInventarioRepository.cs','''
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
namespace AbarrotesControl.Core.Interfaces;
public interface IInventarioRepository
{
    Task<AjusteDto> InsertAsync(AjusteStock ajuste);
    Task<List<AjusteDto>> GetAjustesAsync();
    Task<AjusteDto?> GetAjusteAsync(int id);
    Task<PaginaDto<MovimientoDto>> GetMovimientosAsync(MovimientoFiltro filtro);
    Task<MovimientoDto?> GetMovimientoAsync(int id);
}
''')
write(infra+'Repositories/InventarioRepository.cs','''
using System.Net;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace AbarrotesControl.Infrastructure.Repositories;
public class InventarioRepository(AbarrotesControlContext context) : IInventarioRepository
{
    private IQueryable<AjusteDto> Ajustes() => context.AjustesStock.AsNoTracking().Select(a => new AjusteDto(
        a.Id, a.ProductoId, a.Producto.Nombre, a.UsuarioId, a.Usuario.Nombre, a.Tipo, a.Cantidad, a.Motivo, a.FechaAjuste,
        context.MovimientosStock.Where(m => m.Tipo == "AJUSTE" && m.ReferenciaId == a.Id).Select(m => (int?)m.StockResultante).FirstOrDefault()));
    private IQueryable<MovimientoDto> Movimientos() => context.MovimientosStock.AsNoTracking().Select(m => new MovimientoDto(
        m.Id, m.ProductoId, m.Producto.Nombre, m.UsuarioId, m.Usuario.Nombre, m.Tipo, m.Cantidad, m.StockResultante, m.ReferenciaId, m.FechaMovimiento));
    public Task<List<AjusteDto>> GetAjustesAsync() => Ajustes().OrderByDescending(x => x.Id).Take(100).ToListAsync();
    public Task<AjusteDto?> GetAjusteAsync(int id) => Ajustes().SingleOrDefaultAsync(x => x.Id == id);
    public Task<MovimientoDto?> GetMovimientoAsync(int id) => Movimientos().SingleOrDefaultAsync(x => x.Id == id);
    public async Task<PaginaDto<MovimientoDto>> GetMovimientosAsync(MovimientoFiltro f)
    {
        var q = Movimientos();
        if (f.ProductoId.HasValue) q = q.Where(x => x.ProductoId == f.ProductoId);
        if (f.UsuarioId.HasValue) q = q.Where(x => x.UsuarioId == f.UsuarioId);
        if (f.Tipo is not null) q = q.Where(x => x.Tipo == f.Tipo);
        if (f.Desde.HasValue) q = q.Where(x => x.FechaMovimiento >= f.Desde);
        if (f.Hasta.HasValue) q = q.Where(x => x.FechaMovimiento <= f.Hasta);
        var total = await q.CountAsync();
        q = f.Ascendente ? q.OrderBy(x => x.FechaMovimiento).ThenBy(x => x.Id) : q.OrderByDescending(x => x.FechaMovimiento).ThenByDescending(x => x.Id);
        return new(await q.Skip((f.Pagina - 1) * f.Tamano).Take(f.Tamano).ToListAsync(), total, f.Pagina, f.Tamano);
    }
    public async Task<AjusteDto> InsertAsync(AjusteStock ajuste)
    {
        await using var tx = await context.Database.BeginTransactionAsync();
        var producto = (await context.Productos.FromSqlInterpolated($"SELECT * FROM productos WHERE id = {ajuste.ProductoId} FOR UPDATE").ToListAsync()).SingleOrDefault();
        if (producto is null || !producto.Activo) throw new BusinessException("Producto inexistente o inactivo.", HttpStatusCode.NotFound);
        var resultante = (long)producto.StockActual + ajuste.Cantidad;
        if (resultante < 0 || resultante > int.MaxValue) throw new BusinessException("El ajuste produciría un stock inválido.", HttpStatusCode.Conflict);
        producto.StockActual = (int)resultante;
        context.AjustesStock.Add(ajuste);
        await context.SaveChangesAsync();
        context.MovimientosStock.Add(new MovimientoStock { ProductoId = ajuste.ProductoId, UsuarioId = ajuste.UsuarioId,
            Tipo = "AJUSTE", Cantidad = ajuste.Cantidad, StockResultante = producto.StockActual,
            ReferenciaId = ajuste.Id, FechaMovimiento = ajuste.FechaAjuste });
        await context.SaveChangesAsync();
        var resultado = (await GetAjusteAsync(ajuste.Id))!;
        await tx.CommitAsync();
        return resultado;
    }
}
''')
write(svc+'Validators/InventarioValidators.cs','''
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
''')
write(svc+'Interfaces/IInventarioService.cs','''
using AbarrotesControl.Core.DTOs;
namespace AbarrotesControl.Services.Interfaces;
public interface IInventarioService
{
    Task<AjusteDto> CreateAsync(CrearAjusteDto dto);
    Task<List<AjusteDto>> GetAjustesAsync();
    Task<AjusteDto> GetAjusteAsync(int id);
    Task<PaginaDto<MovimientoDto>> GetMovimientosAsync(MovimientoFiltro filtro);
    Task<MovimientoDto> GetMovimientoAsync(int id);
}
''')
write(svc+'Services/InventarioService.cs','''
using System.Net;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
using AbarrotesControl.Services.Validators;
using FluentValidation;
namespace AbarrotesControl.Services.Services;
public class InventarioService(IInventarioRepository repository, IUsuarioActual usuario) : IInventarioService
{
    public async Task<AjusteDto> CreateAsync(CrearAjusteDto dto)
    {
        await new CrearAjusteDtoValidator().ValidateAndThrowAsync(dto);
        return await repository.InsertAsync(new AjusteStock { ProductoId = dto.ProductoId, Tipo = dto.Tipo,
            Cantidad = dto.Cantidad, Motivo = dto.Motivo.Trim(), UsuarioId = usuario.Id, FechaAjuste = DateTime.Now });
    }
    public Task<List<AjusteDto>> GetAjustesAsync() => repository.GetAjustesAsync();
    public async Task<AjusteDto> GetAjusteAsync(int id) => await repository.GetAjusteAsync(id)
        ?? throw new BusinessException("Ajuste inexistente.", HttpStatusCode.NotFound);
    public async Task<PaginaDto<MovimientoDto>> GetMovimientosAsync(MovimientoFiltro filtro)
    {
        await new MovimientoFiltroValidator().ValidateAndThrowAsync(filtro);
        return await repository.GetMovimientosAsync(filtro);
    }
    public async Task<MovimientoDto> GetMovimientoAsync(int id) => await repository.GetMovimientoAsync(id)
        ?? throw new BusinessException("Movimiento inexistente.", HttpStatusCode.NotFound);
}
''')
