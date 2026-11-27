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
