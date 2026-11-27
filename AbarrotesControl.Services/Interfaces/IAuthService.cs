using AbarrotesControl.Core.DTOs;
namespace AbarrotesControl.Services.Interfaces;
public interface IAuthService
{
    Task<LoginRespuestaDto> LoginAsync(LoginDto dto);
    Task LogoutAsync();
    Task<bool> ValidateSessionAsync(int id, int version);
}
