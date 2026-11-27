using AbarrotesControl.Api.Filters;
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Services.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/ajustes"), Authorize(Roles = "Almacen")]
public class AjustesController(IInventarioService service, IValidator<int> idValidator) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(new ApiResponse<List<AjusteDto>>(await service.GetAjustesAsync()));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<AjusteDto>(await service.GetAjusteAsync(id)));
    }
    [HttpPost] public async Task<IActionResult> Post(CrearAjusteDto dto)
    {
        var ajuste = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = ajuste.Id }, new ApiResponse<AjusteDto>(ajuste));
    }
}
