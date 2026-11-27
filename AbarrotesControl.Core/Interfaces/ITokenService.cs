using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
namespace AbarrotesControl.Core.Interfaces;
public interface ITokenService
{
    LoginRespuestaDto Create(Usuario usuario);
}
