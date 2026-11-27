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
