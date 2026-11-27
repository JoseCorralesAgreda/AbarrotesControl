using AbarrotesControl.Core.QueryFilters;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AbarrotesControl.Infrastructure.Repositories;

public class ProductoRepository(AbarrotesControlContext context) : BaseRepository<Producto>(context), IProductoRepository
{
    public Task<List<Producto>> GetAllAsync(ProductoQueryFilter filtro)
    {
        var query = Context.Productos.AsNoTracking().Include(x => x.Categoria).AsQueryable();
        if (filtro.Nombre is not null) query = query.Where(x => x.Nombre.Contains(filtro.Nombre));
        if (filtro.CategoriaId.HasValue) query = query.Where(x => x.CategoriaId == filtro.CategoriaId.Value);
        if (filtro.Activo.HasValue) query = query.Where(x => x.Activo == filtro.Activo.Value);
        return query.ToListAsync();
    }

    public Task<Producto?> GetByIdAsync(int id) =>
        Context.Productos.AsNoTracking().Include(x => x.Categoria).FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Producto> EditAsync(int id, Action<Producto> modificar)
    {
        await using var tx = await Context.Database.BeginTransactionAsync();
        var producto = (await Context.Productos.FromSqlInterpolated($"SELECT * FROM productos WHERE id = {id} FOR UPDATE").ToListAsync()).SingleOrDefault()
            ?? throw new AbarrotesControl.Core.Exceptions.BusinessException("Producto inexistente.", System.Net.HttpStatusCode.NotFound);
        modificar(producto);
        await Context.SaveChangesAsync();
        await tx.CommitAsync();
        return (await GetByIdAsync(id))!;
    }

    public Task<bool> ExisteNombreAsync(string nombre) =>
        Context.Productos.AnyAsync(x => x.Nombre == nombre);

    public async Task<Producto> InsertAsync(Producto producto)
    {
        Context.Productos.Add(producto);
        await Context.SaveChangesAsync();
        await Context.Entry(producto).Reference(x => x.Categoria).LoadAsync();
        return producto;
    }
}
