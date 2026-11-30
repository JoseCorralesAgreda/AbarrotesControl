using System.Net;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace AbarrotesControl.Infrastructure.Repositories;
public class InventarioRepository(AbarrotesControlContext context) : IInventarioRepository
{
    private IQueryable<AjusteDto> Ajustes(IQueryable<AjusteStock> query) => query.Select(a => new AjusteDto(
        a.Id, a.ProductoId, a.Producto.Nombre, a.UsuarioId, a.Usuario.Nombre, a.Tipo, a.Cantidad, a.Motivo, a.FechaAjuste,
        context.MovimientosStock.Where(m => m.Tipo == "AJUSTE" && m.ReferenciaId == a.Id).Select(m => (int?)m.StockResultante).FirstOrDefault()));
    // Lecturas del historial con Dapper; las escrituras conservan la transacción EF.
    private const string MovimientoSelect = """
        SELECT m.id AS Id, m.producto_id AS ProductoId, p.nombre AS Producto,
               m.usuario_id AS UsuarioId, u.nombre AS Usuario, m.tipo AS Tipo,
               m.cantidad AS Cantidad, m.stock_resultante AS StockResultante,
               m.referencia_id AS ReferenciaId, m.fecha_movimiento AS FechaMovimiento
        FROM movimientos_stock m
        INNER JOIN productos p ON p.id = m.producto_id
        INNER JOIN usuarios u ON u.id = m.usuario_id
        """;
    public Task<List<AjusteDto>> GetAjustesAsync() => Ajustes(context.AjustesStock.AsNoTracking().OrderByDescending(x => x.Id).Take(100)).ToListAsync();
    public Task<AjusteDto?> GetAjusteAsync(int id) => Ajustes(context.AjustesStock.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync();
    public Task<MovimientoDto?> GetMovimientoAsync(int id) =>
        context.Database.GetDbConnection().QuerySingleOrDefaultAsync<MovimientoDto>(
            MovimientoSelect + " WHERE m.id = @Id", new { Id = id },
            transaction: context.Database.CurrentTransaction?.GetDbTransaction());
    public async Task<PaginaDto<MovimientoDto>> GetMovimientosAsync(MovimientoFiltro f)
    {
        var condiciones = new List<string>();
        if (f.ProductoId.HasValue) condiciones.Add("m.producto_id = @ProductoId");
        if (f.UsuarioId.HasValue) condiciones.Add("m.usuario_id = @UsuarioId");
        if (f.Tipo is not null) condiciones.Add("m.tipo = @Tipo");
        if (f.Desde.HasValue) condiciones.Add("m.fecha_movimiento >= @Desde");
        if (f.Hasta.HasValue) condiciones.Add("m.fecha_movimiento <= @Hasta");
        var where = condiciones.Count == 0 ? "" : " WHERE " + string.Join(" AND ", condiciones);
        // Solo se concatenan fragmentos internos; todos los valores externos son parámetros.
        var orden = f.Ascendente ? "ASC" : "DESC";
        var sql = "SELECT COUNT(*) FROM movimientos_stock m" + where + "; " +
            MovimientoSelect + where +
            $" ORDER BY m.fecha_movimiento {orden}, m.id {orden} LIMIT @Tamano OFFSET @Offset;";
        var parametros = new {
            f.ProductoId, f.UsuarioId, f.Tipo, f.Desde, f.Hasta, f.Tamano,
            Offset = (f.Pagina - 1) * f.Tamano
        };
        // El DbContext es propietario de la conexión; Dapper administra su apertura
        // para esta lectura y el GridReader se libera al terminar.
        using var resultados = await context.Database.GetDbConnection().QueryMultipleAsync(
            sql, parametros, transaction: context.Database.CurrentTransaction?.GetDbTransaction());
        var total = await resultados.ReadSingleAsync<int>();
        var items = (await resultados.ReadAsync<MovimientoDto>()).ToList();
        return new(items, total, f.Pagina, f.Tamano);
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
