using System.Text.Json;

namespace AbarrotesControl.Core.DTOs;

// Undefined significa omitido; Null es una asignación explícita.
public class PatchProductoDto
{
    public JsonElement Nombre { get; set; }
    public JsonElement CategoriaId { get; set; }
    public JsonElement PrecioVenta { get; set; }
    public JsonElement StockMinimo { get; set; }
    public JsonElement FechaVencimiento { get; set; }
    public JsonElement Activo { get; set; }
}
