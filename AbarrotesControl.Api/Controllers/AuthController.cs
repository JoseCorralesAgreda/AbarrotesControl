using AbarrotesControl.Api.Response;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace AbarrotesControl.Api.Controllers;
[ApiController, Route("api/auth")]
public class AuthController(IAuthService auth, IUsuarioService usuarios, IUsuarioActual actual) : ControllerBase
{
    [AllowAnonymous, HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginDto dto) => Ok(new ApiResponse<LoginRespuestaDto>(await auth.LoginAsync(dto)));
    [HttpPost("logout")]
    public async Task<IActionResult> Logout() { await auth.LogoutAsync(); return NoContent(); }
    [HttpGet("me")]
    public async Task<IActionResult> Me() => Ok(new ApiResponse<UsuarioDto>(await usuarios.GetByIdAsync(actual.Id)));
}
