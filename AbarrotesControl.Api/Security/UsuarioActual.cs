using System.Net;
using System.Security.Claims;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
namespace AbarrotesControl.Api.Security;
public class UsuarioActual(IHttpContextAccessor accessor) : IUsuarioActual
{
    public int Id => int.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new BusinessException("Debe iniciar sesión.", HttpStatusCode.Unauthorized);
}
