using System.Text.Json;
using AbarrotesControl.Core.DTOs;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Services.Services;
using AbarrotesControl.Services.Validators;

namespace AbarrotesControl.Tests;

public class ReglasTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(-1, 0, false)]
    [InlineData(10, -1, false)]
    [InlineData(10.123, 0, false)]
    [InlineData(10, 0, true)]
    public void RN02_RN03_PrecioYMinimo(decimal precio, int minimo, bool valido)
    {
        var dto = new CrearProductoDto { Nombre = "Arroz", CategoriaId = 1, PrecioVenta = precio, StockMinimo = minimo };
        Assert.Equal(valido, new CrearProductoDtoValidator().Validate(dto).IsValid);
    }
    [Fact]
    public void RN04_VencimientoPasado()
    {
        var dto = new CrearProductoDto { Nombre = "Arroz", CategoriaId = 1, PrecioVenta = 1, FechaVencimiento = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)) };
        Assert.False(new CrearProductoDtoValidator().Validate(dto).IsValid);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RN12_CantidadesInvalidas(int cantidad)
    {
        var dto = new CrearVentaDto { Detalles = [new CrearDetalleVentaDto { ProductoId = 1, Cantidad = cantidad }] };
        Assert.False(new CrearVentaDtoValidator().Validate(dto).IsValid);
    }
    [Fact]
    public void RN12_DuplicadosYVacio()
    {
        var validator = new CrearVentaDtoValidator();
        Assert.False(validator.Validate(new CrearVentaDto()).IsValid);
        Assert.False(validator.Validate(new CrearVentaDto() { Detalles = [new() { ProductoId = 1, Cantidad = 1 }, new() { ProductoId = 1, Cantidad = 1 }] }).IsValid);
    }
    [Fact]
    public void RN06_RN07_RN11_EntradasInvalidas()
    {
        var validator = new CrearEntradaDtoValidator();
        var dto = new CrearEntradaDto { ProveedorId = 1, FechaEntrada = DateOnly.FromDateTime(DateTime.Today), Detalles = [new() { ProductoId = 1, Cantidad = 1, CostoUnitario = 1 }] };
        Assert.True(validator.Validate(dto).IsValid);
        dto.FechaEntrada = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        Assert.False(validator.Validate(dto).IsValid);
        dto.FechaEntrada = DateOnly.FromDateTime(DateTime.Today);
        dto.Detalles[0].CostoUnitario = 0;
        Assert.False(validator.Validate(dto).IsValid);
        dto.Detalles[0].CostoUnitario = 1; dto.Detalles.Add(dto.Detalles[0]);
        Assert.False(validator.Validate(dto).IsValid);
        dto.Detalles.Clear(); Assert.False(validator.Validate(dto).IsValid);
    }
    [Fact]
    public void Password_HashConSal_Verificacion()
    {
        const string password = "UnaClaveLarga1!";
        var first = PasswordService.Hash(password); var second = PasswordService.Hash(password);
        Assert.NotEqual(first, second); Assert.DoesNotContain(password, first);
        Assert.True(PasswordService.Verify(password, first));
        Assert.False(PasswordService.Verify("incorrecta", first));
        Assert.False(PasswordService.Verify(password, "HASH_DE_EJEMPLO"));
    }
    [Theory]
    [InlineData("corta")]
    [InlineData("abcdefghijklmnop")]
    [InlineData("ABCDEFGHIJKLMN12!")]
    [InlineData("Abcdefghijklmnop")]
    public void Password_RechazaDebiles(string password) => Assert.False(new PasswordValidator().Validate(password).IsValid);
    [Fact]
    public void Patch_OmitidoYNullSonDistintos()
    {
        var empty = JsonSerializer.Deserialize<PatchProductoDto>("{}")!;
        var clear = JsonSerializer.Deserialize<PatchProductoDto>("{\"FechaVencimiento\":null}")!;
        var date = (DateOnly?)new DateOnly(2030, 1, 1);
        Assert.Equal(date, PatchFields.Value(empty.FechaVencimiento, date, "fecha", true));
        Assert.Null(PatchFields.Value(clear.FechaVencimiento, date, "fecha", true));
        Assert.Throws<BusinessException>(() => PatchFields.Value(clear.FechaVencimiento, "nombre", "nombre"));
    }
    [Theory]
    [InlineData("PERDIDA", -1, true)]
    [InlineData("ROTURA", -1, true)]
    [InlineData("VENCIMIENTO", -1, true)]
    [InlineData("CORRECCION", 1, true)]
    [InlineData("CORRECCION", -1, true)]
    [InlineData("CORRECCION", 0, false)]
    [InlineData("PERDIDA", 1, false)]
    [InlineData("INVALIDO", -1, false)]
    public void CU07_SignoYTipo(string tipo, int cantidad, bool valido) =>
        Assert.Equal(valido, new CrearAjusteDtoValidator().Validate(new CrearAjusteDto(1, tipo, cantidad, "Recuento")).IsValid);
    [Fact]
    public void CU08_FiltrosInvalidos()
    {
        var validator = new MovimientoFiltroValidator();
        Assert.False(validator.Validate(new MovimientoFiltro() { Pagina = 0 }).IsValid);
        Assert.False(validator.Validate(new MovimientoFiltro() { Tamano = 101 }).IsValid);
        Assert.False(validator.Validate(new MovimientoFiltro() { Tipo = "OTRO" }).IsValid);
        Assert.False(validator.Validate(new MovimientoFiltro() { Desde = DateTime.Today, Hasta = DateTime.Today.AddDays(-1) }).IsValid);
    }
}
