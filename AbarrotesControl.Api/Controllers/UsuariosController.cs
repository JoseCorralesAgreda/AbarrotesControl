using AbarrotesControl.Api.Filters;
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Services.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/usuarios"), Authorize(Roles = "Administrador")]
public class UsuariosController(IUsuarioService service, IValidator<int> idValidator) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(new ApiResponse<List<UsuarioDto>>(await service.GetAllAsync()));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<UsuarioDto>(await service.GetByIdAsync(id)));
    }
    [HttpPost] public async Task<IActionResult> Post(CrearUsuarioDto dto)
    {
        var usuario = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = usuario.Id }, new ApiResponse<UsuarioDto>(usuario));
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, ActualizarUsuarioDto dto)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<UsuarioDto>(await service.UpdateAsync(id, dto)));
    }
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(int id, PatchUsuarioDto dto)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<UsuarioDto>(await service.PatchAsync(id, dto)));
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        await service.DeleteAsync(id);
        return NoContent();
    }
}
