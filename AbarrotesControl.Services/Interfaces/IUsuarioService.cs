using AbarrotesControl.Core.DTOs;
namespace AbarrotesControl.Services.Interfaces;
public interface IUsuarioService
{
    Task<List<UsuarioDto>> GetAllAsync();
    Task<UsuarioDto> GetByIdAsync(int id);
    Task<UsuarioDto> CreateAsync(CrearUsuarioDto dto);
    Task<UsuarioDto> UpdateAsync(int id, ActualizarUsuarioDto dto);
    Task<UsuarioDto> PatchAsync(int id, PatchUsuarioDto dto);
    Task DeleteAsync(int id);
}
