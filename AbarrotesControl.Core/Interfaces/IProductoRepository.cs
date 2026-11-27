using AbarrotesControl.Core.QueryFilters;
using AbarrotesControl.Core.Entities;

namespace AbarrotesControl.Core.Interfaces;

public interface IProductoRepository : IBaseRepository<Producto>
{
    Task<List<Producto>> GetAllAsync(ProductoQueryFilter filtro);
    Task<Producto?> GetByIdAsync(int id);
    Task<bool> ExisteNombreAsync(string nombre);
    Task<Producto> EditAsync(int id, Action<Producto> modificar);
    Task<Producto> InsertAsync(Producto producto);
}
