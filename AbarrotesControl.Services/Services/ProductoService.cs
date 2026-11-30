using AbarrotesControl.Core.QueryFilters;
using System.Net;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Core.Exceptions;
using AbarrotesControl.Core.Interfaces;
using AbarrotesControl.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace AbarrotesControl.Services.Services;

public class ProductoService(IProductoRepository productos, IBaseRepository<Categoria> categorias,
    IUsuarioActual usuarioActual) : IProductoService
{
    public async Task<IEnumerable<Producto>> GetAllAsync(ProductoQueryFilter filtro) => await productos.GetAllAsync(filtro);

    public async Task<Producto> GetByIdAsync(int id) => await productos.GetByIdAsync(id)
        ?? throw new BusinessException($"No existe el producto con id {id}.", HttpStatusCode.NotFound);

    public async Task<Producto> UpdateAsync(int id, AbarrotesControl.Core.DTOs.ActualizarProductoDto dto)
    {
        if (await categorias.GetById(dto.CategoriaId) is null)
            throw new BusinessException("Categoría inexistente.", HttpStatusCode.NotFound);
        return await productos.EditAsync(id, p => Apply(p, dto));
    }
    public async Task<Producto> PatchAsync(int id, AbarrotesControl.Core.DTOs.PatchProductoDto dto)
    {
        if (dto.CategoriaId.ValueKind != System.Text.Json.JsonValueKind.Undefined &&
            await categorias.GetById(PatchFields.Value(dto.CategoriaId, 0, "categoriaId")) is null)
            throw new BusinessException("Categoría inexistente.", HttpStatusCode.NotFound);
        return await productos.EditAsync(id, p => Apply(p, new() {
            Nombre = PatchFields.Value(dto.Nombre, p.Nombre, "nombre"),
            CategoriaId = PatchFields.Value(dto.CategoriaId, p.CategoriaId, "categoriaId"),
            PrecioVenta = PatchFields.Value(dto.PrecioVenta, p.PrecioVenta, "precioVenta"),
            StockMinimo = PatchFields.Value(dto.StockMinimo, p.StockMinimo, "stockMinimo"),
            FechaVencimiento = PatchFields.Value(dto.FechaVencimiento, p.FechaVencimiento, "fechaVencimiento", true),
            Activo = PatchFields.Value(dto.Activo, p.Activo, "activo")
        }, dto.FechaVencimiento.ValueKind != System.Text.Json.JsonValueKind.Undefined));
    }
    private static void Apply(Producto p, AbarrotesControl.Core.DTOs.ActualizarProductoDto dto, bool validarFecha = true)
    {
        var validator = new AbarrotesControl.Services.Validators.CrearProductoDtoValidator();
        FluentValidation.DefaultValidatorExtensions.ValidateAndThrow(validator, new AbarrotesControl.Core.DTOs.CrearProductoDto {
            Nombre = dto.Nombre, CategoriaId = dto.CategoriaId, PrecioVenta = dto.PrecioVenta,
            // Un producto puede vencer después de su alta. Conservar esa fecha
            // permite corregir su nombre o desactivarlo sin falsear el vencimiento.
            StockMinimo = dto.StockMinimo, FechaVencimiento = validarFecha && dto.FechaVencimiento != p.FechaVencimiento ? dto.FechaVencimiento : null });
        p.Nombre = dto.Nombre.Trim(); p.CategoriaId = dto.CategoriaId; p.PrecioVenta = dto.PrecioVenta;
        p.StockMinimo = dto.StockMinimo; p.FechaVencimiento = dto.FechaVencimiento; p.Activo = dto.Activo;
    }
    public async Task DeleteAsync(int id) => await productos.EditAsync(id, p => p.Activo = false);

    public async Task<Producto> InsertAsync(Producto producto)
    {
        producto.Nombre = producto.Nombre.Trim();
        if (await categorias.GetById(producto.CategoriaId) is null)
            throw new BusinessException($"No existe la categoría con id {producto.CategoriaId}.", HttpStatusCode.NotFound);
        // RN-01: rechazar nombres de producto duplicados.
        if (await productos.ExisteNombreAsync(producto.Nombre))
            throw new BusinessException("Ya existe un producto con ese nombre", HttpStatusCode.Conflict);

        // RN-05: todo producto inicia con stock cero.
        producto.StockActual = 0;
        producto.Activo = true;
        producto.FechaRegistro = DateTime.Now;
        producto.CreadoPor = usuarioActual.Id;
        try
        {
            return await productos.InsertAsync(producto);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new BusinessException("Ya existe un producto con ese nombre", HttpStatusCode.Conflict);
        }
    }
}
