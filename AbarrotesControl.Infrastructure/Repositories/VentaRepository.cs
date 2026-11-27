using AbarrotesControl.Core.QueryFilters;
using System.Net;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AbarrotesControl.Infrastructure.Repositories;

public class VentaRepository(AbarrotesControlContext context) : BaseRepository<Venta>(context), IVentaRepository
{
    public Task<Venta?> GetByIdAsync(int id) => Context.Ventas.AsNoTracking()
        .Include(x => x.Detalles).ThenInclude(x => x.Producto).FirstOrDefaultAsync(x => x.Id == id);

    public Task<List<Venta>> GetAllAsync(VentaQueryFilter filtro)
    {
        var query = Context.Ventas.AsNoTracking()
            .Include(x => x.Detalles).ThenInclude(x => x.Producto).AsQueryable();
        if (filtro.Desde.HasValue)
        {
            var desde = filtro.Desde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.FechaVenta >= desde);
        }
        if (filtro.Hasta.HasValue)
        {
            var hasta = filtro.Hasta.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.FechaVenta.Date <= hasta);
        }
        return query.OrderByDescending(x => x.FechaVenta).ThenByDescending(x => x.Id).Take(50).ToListAsync();
    }

    public async Task<Venta> InsertAsync(Venta venta)
    {
        // RN-15: guardar venta, descuento de stock y movimientos en una transacción.
        await using var transaction = await Context.Database.BeginTransactionAsync();
        try
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            foreach (var detalle in venta.Detalles.OrderBy(x => x.ProductoId))
            {
                var producto = (await Context.Productos.FromSqlInterpolated($"SELECT * FROM productos WHERE id = {detalle.ProductoId} FOR UPDATE").AsNoTracking().ToListAsync()).SingleOrDefault();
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
            Context.Ventas.Add(venta);
            await Context.SaveChangesAsync();
            foreach (var detalle in venta.Detalles.OrderBy(x => x.ProductoId))
            {
                // RN-15: descontar stock atómicamente solo si hay existencias suficientes.
                var actualizados = await Context.Productos
                    .Where(x => x.Id == detalle.ProductoId && x.Activo && x.StockActual >= detalle.Cantidad)
                    .ExecuteUpdateAsync(update => update.SetProperty(
                        x => x.StockActual, x => x.StockActual - detalle.Cantidad));
                if (actualizados != 1)
                {
                    var producto = await Context.Productos.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.Id == detalle.ProductoId);
                    throw new BusinessException("Stock insuficiente", HttpStatusCode.Conflict, new[]
                    {
                        new { productoId = detalle.ProductoId, producto = producto?.Nombre,
                            motivo = "Stock insuficiente o producto inactivo", disponible = producto?.StockActual ?? 0,
                            solicitado = detalle.Cantidad }
                    });
                }

                var stockResultante = await Context.Productos.Where(x => x.Id == detalle.ProductoId)
                    .Select(x => x.StockActual).SingleAsync();
                Context.MovimientosStock.Add(new MovimientoStock
                {
                    ProductoId = detalle.ProductoId, UsuarioId = venta.UsuarioId, Tipo = "VENTA",
                    Cantidad = -detalle.Cantidad, StockResultante = stockResultante,
                    ReferenciaId = venta.Id, FechaMovimiento = venta.FechaVenta
                });
            }
            await Context.SaveChangesAsync();
            var resultado = await GetByIdAsync(venta.Id)
                ?? throw new InvalidOperationException("No se pudo recuperar la venta.");
            await transaction.CommitAsync();
            return resultado;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
