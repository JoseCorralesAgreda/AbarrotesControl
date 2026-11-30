using System.Net;
using System.Text.Json;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
using AbarrotesControl.Services.Validators;
using FluentValidation;
namespace AbarrotesControl.Services.Services;
public class UsuarioService(IUsuarioRepository repository) : IUsuarioService
{
    public static UsuarioDto Dto(Usuario u) => new(u.Id, u.Nombre, u.Email, u.Rol, u.Activo);
    public async Task<List<UsuarioDto>> GetAllAsync() => (await repository.GetAllAsync()).Select(Dto).ToList();
    public async Task<UsuarioDto> GetByIdAsync(int id) => Dto(await repository.GetByIdAsync(id)
        ?? throw new BusinessException("Usuario inexistente.", HttpStatusCode.NotFound));
    public async Task<UsuarioDto> CreateAsync(CrearUsuarioDto dto)
    {
        var editable = new ActualizarUsuarioDto { Nombre = dto.Nombre, Email = dto.Email, Rol = dto.Rol, Activo = true };
        Validate(editable);
        var password = dto.Password ?? string.Empty;
        new PasswordValidator().ValidateAndThrow(password);
        if (await repository.GetByEmailAsync(editable.Email) is not null)
            throw new BusinessException("El correo ya está registrado.", HttpStatusCode.Conflict);
        return Dto(await repository.InsertAsync(new Usuario { Nombre = editable.Nombre, Email = editable.Email,
            Rol = editable.Rol, Activo = true, PasswordHash = PasswordService.Hash(password) }));
    }
    private static void Validate(ActualizarUsuarioDto dto)
    {
        dto.Nombre = dto.Nombre?.Trim()!;
        dto.Email = dto.Email?.Trim().ToLowerInvariant()!;
        new ActualizarUsuarioDtoValidator().ValidateAndThrow(dto);
    }
    public async Task<UsuarioDto> UpdateAsync(int id, ActualizarUsuarioDto dto)
    {
        Validate(dto);
        return Dto(await repository.UpdateAsync(id, u => {
            u.Nombre = dto.Nombre; u.Email = dto.Email; u.Rol = dto.Rol; u.Activo = dto.Activo;
        }));
    }
    public async Task<UsuarioDto> PatchAsync(int id, PatchUsuarioDto dto)
    {
        string? hash = null;
        if (dto.Password.ValueKind != JsonValueKind.Undefined)
        {
            var password = PatchFields.Value(dto.Password, "", "password");
            new PasswordValidator().ValidateAndThrow(password);
            hash = PasswordService.Hash(password);
        }
        return Dto(await repository.UpdateAsync(id, u => {
            var editable = new ActualizarUsuarioDto {
                Nombre = PatchFields.Value(dto.Nombre, u.Nombre, "nombre"),
                Email = PatchFields.Value(dto.Email, u.Email, "email"),
                Rol = PatchFields.Value(dto.Rol, u.Rol, "rol"),
                Activo = PatchFields.Value(dto.Activo, u.Activo, "activo") };
            Validate(editable);
            u.Nombre = editable.Nombre; u.Email = editable.Email; u.Rol = editable.Rol; u.Activo = editable.Activo;
            if (hash is not null) u.PasswordHash = hash;
        }));
    }
    public async Task DeleteAsync(int id) => await repository.UpdateAsync(id, u => u.Activo = false);
}
