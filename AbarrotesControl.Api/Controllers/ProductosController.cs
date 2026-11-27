using AbarrotesControl.Api.Filters;
using AbarrotesControl.Core.QueryFilters;
using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Services.Interfaces;
using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AbarrotesControl.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController(IProductoService service, IMapper mapper,
    IValidator<CrearProductoDto> validator,
    IValidator<ProductoQueryFilter> filtroValidator, IValidator<int> idValidator) : ControllerBase
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, ActualizarProductoDto dto)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<ProductoDto>(mapper.Map<ProductoDto>(await service.UpdateAsync(id, dto))));
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(int id, PatchProductoDto dto)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<ProductoDto>(mapper.Map<ProductoDto>(await service.PatchAsync(id, dto))));
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        await service.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProductoQueryFilter filtro)
    {
        await RequestValidation.EnsureValidAsync(filtroValidator, filtro);
        return Ok(new ApiResponse<List<ProductoDto>>(mapper.Map<List<ProductoDto>>(await service.GetAllAsync(filtro))));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await RequestValidation.EnsureValidAsync(idValidator, id);
        return Ok(new ApiResponse<ProductoDto>(mapper.Map<ProductoDto>(await service.GetByIdAsync(id))));
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador")]
    [HttpPost]
    public async Task<IActionResult> Post(CrearProductoDto dto)
    {
        await RequestValidation.EnsureValidAsync(validator, dto);
        var entity = await service.InsertAsync(mapper.Map<Producto>(dto));
        return CreatedAtAction(nameof(GetById), new { id = entity.Id },
            new ApiResponse<ProductoDto>(mapper.Map<ProductoDto>(entity)));
    }
}
