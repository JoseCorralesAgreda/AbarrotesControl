using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AbarrotesControl.Infrastructure.Repositories;

public class EntradaRepository(AbarrotesControlContext context) : BaseRepository<EntradaMercaderia>(context), IEntradaRepository
{
    public Task<List<EntradaMercaderia>> GetAllAsync() => Context.EntradasMercaderia.AsNoTracking()
        .Include(x => x.Proveedor).Include(x => x.Detalles).ThenInclude(x => x.Producto)
        .OrderByDescending(x => x.Id).Take(100).ToListAsync();
    public Task<EntradaMercaderia?> GetByIdAsync(int id) =>
        Context.EntradasMercaderia.AsNoTracking()
            .Include(x => x.Proveedor)
            .Include(x => x.Detalles).ThenInclude(x => x.Producto)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<EntradaMercaderia> InsertAsync(EntradaMercaderia entrada)
    {
        // RN-09: guardar entrada, incremento de stock y movimientos en una transacción.
        await using var transaction = await Context.Database.BeginTransactionAsync();
        try
        {
            if (!await Context.Proveedores.AnyAsync(x => x.Id == entrada.ProveedorId && x.Activo))
                throw new InvalidOperationException("El proveedor ya no está disponible.");

            Context.EntradasMercaderia.Add(entrada);
            await Context.SaveChangesAsync();

            // Incrementos atómicos y orden estable para entradas concurrentes.
            foreach (var detalle in entrada.Detalles.OrderBy(x => x.ProductoId))
            {
                // RN-09: incrementar el stock de forma atómica.
                var actualizados = await Context.Productos
                    .Where(x => x.Id == detalle.ProductoId && x.Activo && x.StockActual <= int.MaxValue - detalle.Cantidad)
                    .ExecuteUpdateAsync(update => update.SetProperty(
                        x => x.StockActual, x => x.StockActual + detalle.Cantidad));
                if (actualizados != 1)
                    throw new InvalidOperationException("Un producto ya no está disponible.");

                // Proyectar desde la BD evita el stock anterior de las entidades rastreadas.
                var stockResultante = await Context.Productos
                    .Where(x => x.Id == detalle.ProductoId)
                    .Select(x => x.StockActual).SingleAsync();
                Context.MovimientosStock.Add(new MovimientoStock
                {
                    ProductoId = detalle.ProductoId,
                    UsuarioId = entrada.UsuarioId,
                    Tipo = "ENTRADA",
                    Cantidad = detalle.Cantidad,
                    StockResultante = stockResultante,
                    ReferenciaId = entrada.Id,
                    FechaMovimiento = entrada.FechaRegistro
                });
            }

            await Context.SaveChangesAsync();

            var resultado = await GetByIdAsync(entrada.Id)
                ?? throw new InvalidOperationException("No se pudo recuperar la entrada.");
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
