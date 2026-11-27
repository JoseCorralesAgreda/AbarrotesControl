using System.Text.Json;
using System.Text.Json.Serialization;
namespace AbarrotesControl.Core.DTOs;
public record UsuarioDto(int Id, string Nombre, string Email, string Rol, bool Activo);
public class CrearUsuarioDto
{
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string Rol { get; set; } = "";
    public string Password { get; set; } = "";
}
public class ActualizarUsuarioDto
{
    [JsonRequired] public string Nombre { get; set; } = "";
    [JsonRequired] public string Email { get; set; } = "";
    [JsonRequired] public string Rol { get; set; } = "";
    [JsonRequired] public bool Activo { get; set; }
}
public class PatchUsuarioDto
{
    public JsonElement Nombre { get; set; }
    public JsonElement Email { get; set; }
    public JsonElement Rol { get; set; }
    public JsonElement Activo { get; set; }
    public JsonElement Password { get; set; }
}
public record LoginDto(string Email, string Password);
public record LoginRespuestaDto(string Token, DateTime Expira, UsuarioDto Usuario);
