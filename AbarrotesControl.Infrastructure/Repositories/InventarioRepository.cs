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
    private IQueryable<AjusteDto> Ajustes(IQueryable<AjusteStock> query) => query.Select(a => new AjusteDto(
        a.Id, a.ProductoId, a.Producto.Nombre, a.UsuarioId, a.Usuario.Nombre, a.Tipo, a.Cantidad, a.Motivo, a.FechaAjuste,
        context.MovimientosStock.Where(m => m.Tipo == "AJUSTE" && m.ReferenciaId == a.Id).Select(m => (int?)m.StockResultante).FirstOrDefault()));
    private static IQueryable<MovimientoDto> Movimientos(IQueryable<MovimientoStock> query) => query.Select(m => new MovimientoDto(
        m.Id, m.ProductoId, m.Producto.Nombre, m.UsuarioId, m.Usuario.Nombre, m.Tipo, m.Cantidad, m.StockResultante, m.ReferenciaId, m.FechaMovimiento));
    public Task<List<AjusteDto>> GetAjustesAsync() => Ajustes(context.AjustesStock.AsNoTracking().OrderByDescending(x => x.Id).Take(100)).ToListAsync();
    public Task<AjusteDto?> GetAjusteAsync(int id) => Ajustes(context.AjustesStock.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync();
    public Task<MovimientoDto?> GetMovimientoAsync(int id) => Movimientos(context.MovimientosStock.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync();
    public async Task<PaginaDto<MovimientoDto>> GetMovimientosAsync(MovimientoFiltro f)
    {
        var q = context.MovimientosStock.AsNoTracking();
        if (f.ProductoId.HasValue) q = q.Where(x => x.ProductoId == f.ProductoId);
        if (f.UsuarioId.HasValue) q = q.Where(x => x.UsuarioId == f.UsuarioId);
        if (f.Tipo is not null) q = q.Where(x => x.Tipo == f.Tipo);
        if (f.Desde.HasValue) q = q.Where(x => x.FechaMovimiento >= f.Desde);
        if (f.Hasta.HasValue) q = q.Where(x => x.FechaMovimiento <= f.Hasta);
        var total = await q.CountAsync();
        q = f.Ascendente ? q.OrderBy(x => x.FechaMovimiento).ThenBy(x => x.Id) : q.OrderByDescending(x => x.FechaMovimiento).ThenByDescending(x => x.Id);
        return new(await Movimientos(q.Skip((f.Pagina - 1) * f.Tamano).Take(f.Tamano)).ToListAsync(), total, f.Pagina, f.Tamano);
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
