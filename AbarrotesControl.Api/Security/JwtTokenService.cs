using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Services;
using Microsoft.IdentityModel.Tokens;
namespace AbarrotesControl.Api.Security;
public class JwtTokenService(IConfiguration config) : ITokenService
{
    public LoginRespuestaDto Create(Usuario usuario)
    {
        var expires = DateTime.UtcNow.AddMinutes(config.GetValue("Jwt:Minutos", 60));
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Role, usuario.Rol), new Claim("version", usuario.VersionSesion.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) };
        var jwt = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            DateTime.UtcNow, expires, new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), expires, UsuarioService.Dto(usuario));
    }
}
