using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Services.Interfaces;
using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AbarrotesControl.Api.Controllers;

// RN-10: los registros no admiten PUT ni DELETE.
[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Administrador,Almacen")]
[ApiController]
[Route("api/entradas")]
public class EntradasController(IEntradaService service, IMapper mapper,
    IValidator<CrearEntradaDto> validator,
    IValidator<int> idValidator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(new ApiResponse<List<EntradaDto>>(mapper.Map<List<EntradaDto>>(await service.GetAllAsync())));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var validation = await idValidator.ValidateAsync(id);
        if (!validation.IsValid)
            throw new BusinessException("Error de validación", details:
                validation.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
        return Ok(new ApiResponse<EntradaDto>(mapper.Map<EntradaDto>(await service.GetByIdAsync(id))));
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Almacen")]
    [HttpPost]
    public async Task<IActionResult> Post(CrearEntradaDto dto)
    {
        var validation = await validator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw new BusinessException("Error de validación", details:
                validation.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));

        var entity = await service.InsertAsync(mapper.Map<EntradaMercaderia>(dto));
        return CreatedAtAction(nameof(GetById), new { id = entity.Id },
            new ApiResponse<EntradaDto>(mapper.Map<EntradaDto>(entity)));
    }
}
