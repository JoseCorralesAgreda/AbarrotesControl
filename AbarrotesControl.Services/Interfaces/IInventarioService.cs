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
