using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using static AbarrotesControl.Tests.MySqlFixture;

namespace AbarrotesControl.Tests;

public class ApiIntegrationTests(MySqlFixture f) : IClassFixture<MySqlFixture>
{
    [MySqlFact]
    public async Task Swagger_Frontend_JwtExpirado()
    {
        var swagger = await f.Anonymous.GetAsync("/openapi/v1.json");
        // WebApplicationFactory utiliza Development por defecto.
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        var schema = await swagger.Content.ReadFromJsonAsync<JsonElement>();
        var path = schema.GetProperty("paths").GetProperty("/api/productos/{id}");
        foreach (var verb in new[] { "get", "put", "patch", "delete" }) Assert.True(path.TryGetProperty(verb, out _));
        Assert.Equal(HttpStatusCode.OK, (await f.Anonymous.GetAsync("/")).StatusCode);
        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("Jwt__Key")!));
        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken("AbarrotesControl", "AbarrotesControl.Web", [], DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1),
            new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256));
        using var client = f.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/productos")).StatusCode);
    }

    [MySqlFact]
    public async Task RN01_RN06_RN07_RN08_RN11_RN12_ValidacionesHttp()
    {
        var name = "Duplicado " + Guid.NewGuid();
        var dto = new { nombre = name, categoriaId = f.CategoriaId, precioVenta = 2m, stockMinimo = 1 };
        var product = await Data(await f.Admin.PostAsJsonAsync("/api/productos", dto));
        var id = product.GetProperty("id").GetInt32();
        Assert.Equal(0, product.GetProperty("stockActual").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await f.Admin.PostAsJsonAsync("/api/productos", dto)).StatusCode);
        foreach (var body in new object[] {
            new { proveedorId = f.ProveedorId, fechaEntrada = DateOnly.FromDateTime(DateTime.Today), detalles = Array.Empty<object>() },
            new { proveedorId = f.ProveedorId, fechaEntrada = DateOnly.FromDateTime(DateTime.Today.AddDays(1)), detalles = new[] { new { productoId = id, cantidad = 1, costoUnitario = 1 } } },
            new { proveedorId = f.ProveedorId, fechaEntrada = DateOnly.FromDateTime(DateTime.Today), detalles = new[] { new { productoId = id, cantidad = 0, costoUnitario = 0 } } }
        }) Assert.Equal(HttpStatusCode.BadRequest, (await f.Almacen.PostAsJsonAsync("/api/entradas", body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Almacen.PostAsJsonAsync("/api/entradas", new { proveedorId = int.MaxValue, fechaEntrada = DateOnly.FromDateTime(DateTime.Today), detalles = new[] { new { productoId = id, cantidad = 1, costoUnitario = 1 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = id, cantidad = 1 }, new { productoId = id, cantidad = 1 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = id, cantidad = 1.5 } } })).StatusCode);
        await f.Admin.DeleteAsync("/api/productos/" + id);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = id, cantidad = 1 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Almacen.PostAsJsonAsync("/api/ajustes", new { productoId = id, tipo = "CORRECCION", cantidad = 1, motivo = "Prueba" })).StatusCode);
    }
    [MySqlFact]
    public async Task CU01_Login_Roles_Credenciales_Inactivos_Logout()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Anonymous.GetAsync("/api/productos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Vendedor.GetAsync("/api/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Admin.PostAsJsonAsync("/api/ventas", new { detalles = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Anonymous.PostAsJsonAsync("/api/auth/login", new { email = "administrador@test.local", password = "incorrecta" })).StatusCode);
        var created = await Data(await f.Admin.PostAsJsonAsync("/api/usuarios", new { nombre = "Inactivo", email = Guid.NewGuid() + "@test.local", password = f.Password, rol = "Vendedor" }));
        var id = created.GetProperty("id").GetInt32();
        Assert.False(created.TryGetProperty("passwordHash", out _));
        Assert.Equal(HttpStatusCode.NoContent, (await f.Admin.DeleteAsync("/api/usuarios/" + id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Anonymous.PostAsJsonAsync("/api/auth/login", new { email = created.GetProperty("email").GetString(), password = f.Password })).StatusCode);
        using var session = await f.Login("Vendedor");
        Assert.Equal(HttpStatusCode.NoContent, (await session.PostAsJsonAsync("/api/auth/logout", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/productos")).StatusCode);
        // Renovar el cliente compartido tras revocar todas las sesiones del vendedor.
        var login = await Data(await f.Anonymous.PostAsJsonAsync("/api/auth/login", new { email = "vendedor@test.local", password = f.Password }));
        f.Vendedor.DefaultRequestHeaders.Authorization = new("Bearer", login.GetProperty("token").GetString());
    }

    [MySqlFact]
    public async Task CU02_CincoMetodos_PutCompleto_PatchNull_StockProtegido()
    {
        var id = await f.Product(10);
        var original = await Data(await f.Admin.GetAsync("/api/productos/" + id));
        Assert.Equal(10, original.GetProperty("stockActual").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PutAsJsonAsync("/api/productos/" + id, new { nombre = "incompleto" })).StatusCode);
        var expiry = DateOnly.FromDateTime(DateTime.Today.AddDays(20));
        var updated = await Data(await f.Admin.PutAsJsonAsync("/api/productos/" + id, new { nombre = "Editado " + Guid.NewGuid(), categoriaId = f.CategoriaId, precioVenta = 12m, stockMinimo = 5, fechaVencimiento = expiry, activo = true }));
        Assert.Equal(10, updated.GetProperty("stockActual").GetInt32());
        var patch = await Data(await f.Admin.PatchAsJsonAsync("/api/productos/" + id, new { precioVenta = 15m }));
        Assert.Equal(expiry.ToString("yyyy-MM-dd"), patch.GetProperty("fechaVencimiento").GetString());
        var cleared = await Data(await f.Admin.PatchAsJsonAsync("/api/productos/" + id, new { fechaVencimiento = (string?)null }));
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("fechaVencimiento").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PatchAsJsonAsync("/api/productos/" + id, new { nombre = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PatchAsJsonAsync("/api/productos/" + id, new { stockActual = 999 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await f.Admin.DeleteAsync("/api/productos/" + id)).StatusCode);
        Assert.False((await Data(await f.Admin.GetAsync("/api/productos/" + id))).GetProperty("activo").GetBoolean());
        await using var db = f.Db();
        Assert.True(await db.MovimientosStock.AnyAsync(x => x.ProductoId == id));
    }

    [MySqlFact]
    public async Task CU03_CU04_CU07_CU08_FlujoAtomico_Trazabilidad_Inmutabilidad()
    {
        var id = await f.Product();
        var entrada = await Data(await f.Almacen.PostAsJsonAsync("/api/entradas", new { proveedorId = f.ProveedorId, fechaEntrada = DateOnly.FromDateTime(DateTime.Today), detalles = new[] { new { productoId = id, cantidad = 10, costoUnitario = 5m } } }));
        var venta = await Data(await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = id, cantidad = 2 } } }));
        Assert.Equal(21m, venta.GetProperty("total").GetDecimal());
        var ajuste = await Data(await f.Almacen.PostAsJsonAsync("/api/ajustes", new { productoId = id, tipo = "ROTURA", cantidad = -1, motivo = "Envase roto" }));
        Assert.Equal(7, ajuste.GetProperty("stockResultante").GetInt32());
        var page = await Data(await f.Admin.GetAsync($"/api/movimientos?productoId={id}&ascendente=true&tamano=2"));
        Assert.Equal(3, page.GetProperty("total").GetInt32());
        Assert.Equal(2, page.GetProperty("items").GetArrayLength());
        Assert.Equal(10, page.GetProperty("items")[0].GetProperty("cantidad").GetInt32());
        Assert.Equal(-2, page.GetProperty("items")[1].GetProperty("cantidad").GetInt32());
        Assert.Equal("Almacen", page.GetProperty("items")[0].GetProperty("usuario").GetString());
        var movementId = page.GetProperty("items")[0].GetProperty("id").GetInt32();
        await Data(await f.Admin.GetAsync("/api/movimientos/" + movementId));
        await Data(await f.Almacen.GetAsync("/api/ajustes/" + ajuste.GetProperty("id")));
        await Data(await f.Admin.GetAsync("/api/entradas"));
        await Data(await f.Admin.GetAsync("/api/ventas"));
        foreach (var path in new[] { "/api/entradas/" + entrada.GetProperty("id"), "/api/ventas/" + venta.GetProperty("id"), "/api/ajustes/" + ajuste.GetProperty("id"), "/api/movimientos/" + movementId })
            foreach (var method in new[] { HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
                Assert.Equal(HttpStatusCode.MethodNotAllowed, (await f.Admin.SendAsync(new HttpRequestMessage(method, path) { Content = JsonContent.Create(new { }) })).StatusCode);
    }

    [MySqlFact]
    public async Task CU04_Concurrencia_NoStockNegativo()
    {
        var id = await f.Product(5);
        var requests = Enumerable.Range(0, 8).Select(_ => f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = id, cantidad = 1 } } }));
        var responses = await Task.WhenAll(requests);
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        await using var db = f.Db();
        Assert.Equal(0, (await db.Productos.FindAsync(id))!.StockActual);
        Assert.Equal(5, await db.MovimientosStock.CountAsync(x => x.ProductoId == id && x.Tipo == "VENTA"));
    }

    [MySqlFact]
    public async Task CU03_CU04_Rollback_AnteFalloPosteriorAEscritura()
    {
        var id = await f.Product(10);
        await using (var db = f.Db())
        {
            var repository = new EntradaRepository(db);
            var entrada = new EntradaMercaderia { UsuarioId = 2, ProveedorId = f.ProveedorId, FechaEntrada = DateOnly.FromDateTime(DateTime.Today), FechaRegistro = DateTime.Now,
                Detalles = [new DetalleEntrada { ProductoId = id, Cantidad = 1, CostoUnitario = 1 }, new DetalleEntrada { ProductoId = int.MaxValue, Cantidad = 1, CostoUnitario = 1 }] };
            await Assert.ThrowsAnyAsync<Exception>(() => repository.InsertAsync(entrada));
        }
        // Fuerza fallo después de guardar venta y descontar el primer producto.
        var other = await f.Product(2);
        await using (var db = f.Db())
        {
            var triggerSql = string.Concat(
                "CREATE TRIGGER fallo_movimiento BEFORE INSERT ON movimientos_stock FOR EACH ROW BEGIN IF NEW.producto_id = ",
                other.ToString(System.Globalization.CultureInfo.InvariantCulture),
                " AND NEW.tipo = 'VENTA' THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Fallo de prueba'; END IF; END");
            await db.Database.ExecuteSqlRawAsync(triggerSql);
        }
        var response = await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = id, cantidad = 1 }, new { productoId = other, cantidad = 1 } } });
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("Fallo de prueba", await response.Content.ReadAsStringAsync());
        await using var verify = f.Db();
        Assert.Equal(10, (await verify.Productos.FindAsync(id))!.StockActual);
        Assert.Equal(2, (await verify.Productos.FindAsync(other))!.StockActual);
        Assert.False(await verify.DetallesVenta.AnyAsync(x => x.ProductoId == id || x.ProductoId == other));
        await verify.Database.ExecuteSqlRawAsync("DROP TRIGGER fallo_movimiento");
    }

    [MySqlFact]
    public async Task CU05_Alertas_Filtros_RecursosInexistentes()
    {
        var empty = await f.Product(); var low = await f.Product(2);
        var expired = await f.Product(2, DateOnly.FromDateTime(DateTime.Today.AddDays(-1)));
        var soon = await f.Product(4, DateOnly.FromDateTime(DateTime.Today.AddDays(15)));
        foreach (var type in new[] { "SIN_STOCK", "STOCK_BAJO", "VENCIDO", "POR_VENCER" })
            await Data(await f.Admin.GetAsync("/api/alertas?tipo=" + type));
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.GetAsync("/api/alertas?tipo=INVALIDO")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Admin.GetAsync("/api/stock/2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Admin.GetAsync("/api/stock?categoriaId=2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = expired, cantidad = 1 } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await f.Vendedor.PostAsJsonAsync("/api/ventas", new { detalles = new[] { new { productoId = empty, cantidad = 1 } } })).StatusCode);
        var stock = await Data(await f.Admin.GetAsync($"/api/stock?categoriaId={f.CategoriaId}&soloAlertas=true&buscar=Producto"));
        Assert.True(stock.GetArrayLength() >= 4);
    }

    [MySqlFact]
    public async Task CU06_Put_Patch_Duplicados_UltimoAdministrador()
    {
        var email = Guid.NewGuid() + "@test.local";
        var dto = new { nombre = "Usuario", email, rol = "Vendedor", password = f.Password };
        var user = await Data(await f.Admin.PostAsJsonAsync("/api/usuarios", dto));
        var id = user.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Conflict, (await f.Admin.PostAsJsonAsync("/api/usuarios", dto)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PutAsJsonAsync("/api/usuarios/" + id, new { nombre = "Falta" })).StatusCode);
        await Data(await f.Admin.PutAsJsonAsync("/api/usuarios/" + id, new { nombre = "Actualizado", email, rol = "Almacen", activo = true }));
        var patch = await Data(await f.Admin.PatchAsJsonAsync("/api/usuarios/" + id, new { nombre = "Parcial" }));
        Assert.Equal(email, patch.GetProperty("email").GetString());
        Assert.Equal("Almacen", patch.GetProperty("rol").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PatchAsJsonAsync("/api/usuarios/" + id, new { rol = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await f.Admin.DeleteAsync("/api/usuarios/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await f.Admin.PatchAsJsonAsync("/api/usuarios/1", new { rol = "Vendedor" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Admin.GetAsync("/api/usuarios/2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PostAsJsonAsync("/api/usuarios", new { nombre = "Débil", email = "debil@test.local", rol = "Vendedor", password = "123" })).StatusCode);
    }

    [MySqlFact]
    public async Task CU07_Validaciones_StockInsuficiente_Correccion()
    {
        var id = await f.Product(3);
        foreach (var (tipo, cantidad) in new[] { ("ROTURA", 1), ("PERDIDA", 0), ("OTRO", -1) })
            Assert.Equal(HttpStatusCode.BadRequest, (await f.Almacen.PostAsJsonAsync("/api/ajustes", new { productoId = id, tipo, cantidad, motivo = "Prueba" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await f.Almacen.PostAsJsonAsync("/api/ajustes", new { productoId = id, tipo = "PERDIDA", cantidad = -4, motivo = "Prueba" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Almacen.PostAsJsonAsync("/api/ajustes", new { productoId = id, tipo = "ROTURA", cantidad = -1, motivo = "" })).StatusCode);
        var corrected = await Data(await f.Almacen.PostAsJsonAsync("/api/ajustes", new { productoId = id, tipo = "CORRECCION", cantidad = 2, motivo = "Recuento" }));
        Assert.Equal(5, corrected.GetProperty("stockResultante").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Vendedor.GetAsync("/api/ajustes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Almacen.GetAsync("/api/movimientos")).StatusCode);
    }

    [MySqlFact]
    public async Task ValidacionIds_NombreDuplicadoEnEdicion_CambioPasswordRevocaSesion()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PutAsJsonAsync("/api/productos/0", new { nombre = "X", categoriaId = f.CategoriaId, precioVenta = 1m, stockMinimo = 0, fechaVencimiento = (DateOnly?)null, activo = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PatchAsJsonAsync("/api/productos/0", new { precioVenta = 2m })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.DeleteAsync("/api/productos/0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.GetAsync("/api/usuarios/0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PutAsJsonAsync("/api/usuarios/0", new { nombre = "X", email = "x@test.local", rol = "Vendedor", activo = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.PatchAsJsonAsync("/api/usuarios/0", new { nombre = "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.DeleteAsync("/api/usuarios/0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Almacen.GetAsync("/api/ajustes/0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Admin.GetAsync("/api/movimientos/0")).StatusCode);

        var p1 = await Data(await f.Admin.GetAsync("/api/productos/" + await f.Product()));
        var p2Id = await f.Product();
        Assert.Equal(HttpStatusCode.Conflict, (await f.Admin.PatchAsJsonAsync("/api/productos/" + p2Id, new { nombre = p1.GetProperty("nombre").GetString() })).StatusCode);

        var email = "pwd-" + Guid.NewGuid() + "@test.local";
        var created = await Data(await f.Admin.PostAsJsonAsync("/api/usuarios", new { nombre = "Pwd", email, rol = "Vendedor", password = f.Password }));
        var userId = created.GetProperty("id").GetInt32();
        var loginOld = await Data(await f.Anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = f.Password }));
        using var oldClient = f.Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        oldClient.DefaultRequestHeaders.Authorization = new("Bearer", loginOld.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await oldClient.GetAsync("/api/productos")).StatusCode);

        var newPass = f.Password + "9!";
        Assert.Equal(HttpStatusCode.OK, (await f.Admin.PatchAsJsonAsync("/api/usuarios/" + userId, new { password = newPass })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldClient.GetAsync("/api/productos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await f.Anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = newPass })).StatusCode);
    }
}
