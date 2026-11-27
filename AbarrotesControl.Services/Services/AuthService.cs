using System.Net;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
namespace AbarrotesControl.Services.Services;
public class AuthService(IUsuarioRepository usuarios, ITokenService tokens, IUsuarioActual actual) : IAuthService
{
    private static readonly string DummyHash = PasswordService.Hash(Guid.NewGuid().ToString());
    public async Task<LoginRespuestaDto> LoginAsync(LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Password) || dto.Password.Length > 128 || dto.Email.Length > 255)
            throw new BusinessException("Correo y contraseña válidos son obligatorios.");
        var usuario = await usuarios.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        var valido = PasswordService.Verify(dto.Password, usuario?.PasswordHash ?? DummyHash);
        if (usuario is null || !valido || !usuario.Activo)
            throw new BusinessException("Credenciales incorrectas o cuenta inactiva.", HttpStatusCode.Unauthorized);
        return tokens.Create(usuario);
    }
    public async Task LogoutAsync() => await usuarios.UpdateAsync(actual.Id, _ => { });
    public async Task<bool> ValidateSessionAsync(int id, int version)
    {
        var usuario = await usuarios.GetByIdAsync(id);
        return usuario is { Activo: true } && usuario.VersionSesion == version;
    }
}
