using System.Text.Json.Serialization;

namespace AbarrotesControl.Core.DTOs;

public class ActualizarProductoDto
{
    [JsonRequired] public string Nombre { get; set; } = string.Empty;
    [JsonRequired] public int CategoriaId { get; set; }
    [JsonRequired] public decimal PrecioVenta { get; set; }
    [JsonRequired] public int StockMinimo { get; set; }
    [JsonRequired] public DateOnly? FechaVencimiento { get; set; }
    [JsonRequired] public bool Activo { get; set; }
}
