namespace AbarrotesControl.Core.DTOs;
public record CrearAjusteDto(int ProductoId, string Tipo, int Cantidad, string Motivo);
public record AjusteDto(int Id, int ProductoId, string Producto, int UsuarioId, string Usuario,
    string Tipo, int Cantidad, string Motivo, DateTime FechaAjuste, int? StockResultante);
public record MovimientoDto(int Id, int ProductoId, string Producto, int UsuarioId, string Usuario,
    string Tipo, int Cantidad, int StockResultante, int? ReferenciaId, DateTime FechaMovimiento);
public record PaginaDto<T>(List<T> Items, int Total, int Pagina, int Tamano);
public class MovimientoFiltro
{
    public int? ProductoId { get; set; }
    public int? UsuarioId { get; set; }
    public string? Tipo { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool Ascendente { get; set; }
    public int Pagina { get; set; } = 1;
    public int Tamano { get; set; } = 25;
}
