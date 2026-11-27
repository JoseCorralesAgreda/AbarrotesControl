using AbarrotesControl.Core.Entities;
namespace AbarrotesControl.Core.Interfaces;
public interface IUsuarioRepository
{
    Task<List<Usuario>> GetAllAsync();
    Task<Usuario?> GetByIdAsync(int id);
    Task<Usuario?> GetByEmailAsync(string email);
    Task<Usuario> InsertAsync(Usuario usuario);
    Task<Usuario> UpdateAsync(int id, Action<Usuario> modificar);
}
