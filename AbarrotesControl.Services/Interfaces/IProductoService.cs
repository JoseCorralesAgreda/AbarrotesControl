using AbarrotesControl.Core.QueryFilters;
using AbarrotesControl.Core.Entities;

namespace AbarrotesControl.Services.Interfaces;

public interface IProductoService
{
    Task<IEnumerable<Producto>> GetAllAsync(ProductoQueryFilter filtro);
    Task<Producto> GetByIdAsync(int id);
    Task<Producto> UpdateAsync(int id, AbarrotesControl.Core.DTOs.ActualizarProductoDto dto);
    Task<Producto> PatchAsync(int id, AbarrotesControl.Core.DTOs.PatchProductoDto dto);
    Task DeleteAsync(int id);
    Task<Producto> InsertAsync(Producto producto);
}
