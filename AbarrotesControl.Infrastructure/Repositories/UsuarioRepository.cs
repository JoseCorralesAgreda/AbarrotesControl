using System.Net;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace AbarrotesControl.Infrastructure.Repositories;
public class UsuarioRepository(AbarrotesControlContext context) : IUsuarioRepository
{
    public Task<List<Usuario>> GetAllAsync() => context.Usuarios.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    public Task<Usuario?> GetByIdAsync(int id) => context.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    public Task<Usuario?> GetByEmailAsync(string email) => context.Usuarios.AsNoTracking().SingleOrDefaultAsync(x => x.Email == email);
    public async Task<Usuario> InsertAsync(Usuario usuario)
    {
        context.Usuarios.Add(usuario);
        await context.SaveChangesAsync();
        return usuario;
    }
    public async Task<Usuario> UpdateAsync(int id, Action<Usuario> modificar)
    {
        await using var tx = await context.Database.BeginTransactionAsync();
        // Bloqueo estable de usuarios: dos administradores no pueden desactivarse mutuamente.
        var usuarios = await context.Usuarios.FromSqlRaw("SELECT * FROM usuarios ORDER BY id FOR UPDATE").ToListAsync();
        var usuario = usuarios.SingleOrDefault(x => x.Id == id)
            ?? throw new BusinessException("Usuario inexistente.", HttpStatusCode.NotFound);
        var eraAdministrador = usuario.Activo && usuario.Rol == "Administrador";
        modificar(usuario);
        usuario.VersionSesion++;
        if (eraAdministrador && !usuarios.Any(x => x.Activo && x.Rol == "Administrador"))
            throw new BusinessException("Debe permanecer al menos un administrador activo.", HttpStatusCode.Conflict);
        if (usuarios.Any(x => x.Id != id && string.Equals(x.Email, usuario.Email, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessException("El correo ya está registrado.", HttpStatusCode.Conflict);
        await context.SaveChangesAsync();
        await tx.CommitAsync();
        return usuario;
    }
}
