using AbarrotesControl.Api.Filters;
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Services.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/movimientos"), Authorize(Roles = "Administrador")]
public class MovimientosController(IInventarioService service, IValidator<int> idValidator) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll([FromQuery] MovimientoFiltro filtro) => Ok(new ApiResponse<PaginaDto<MovimientoDto>>(await service.GetMovimientosAsync(filtro)));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<MovimientoDto>(await service.GetMovimientoAsync(id)));
    }
}
