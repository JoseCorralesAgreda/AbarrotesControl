using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AbarrotesControl.Api;
using AbarrotesControl.Core.Entities;
using AbarrotesControl.Infrastructure.Data;
using AbarrotesControl.Services.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace AbarrotesControl.Tests;

public sealed class MySqlFactAttribute : FactAttribute
{
    public MySqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ABARROTES_TEST_MYSQL")))
            Skip = "Configure ABARROTES_TEST_MYSQL para ejecutar contra una base MySQL aislada.";
    }
}

public sealed class MySqlFixture : IAsyncLifetime
{
    public string ConnectionString { get; private set; } = "";
    public string Password { get; } = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(14));
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Anonymous { get; private set; } = null!;
    public HttpClient Admin { get; private set; } = null!;
    public HttpClient Almacen { get; private set; } = null!;
    public HttpClient Vendedor { get; private set; } = null!;
    public int CategoriaId { get; private set; }
    public int ProveedorId { get; private set; }
    public async Task InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("ABARROTES_TEST_MYSQL");
        if (string.IsNullOrWhiteSpace(configured)) return;
        var cs = new MySqlConnectionStringBuilder(configured) { Database = "" };
        var name = "abarrotes_test_" + Guid.NewGuid().ToString("N");
        await using (var connection = new MySqlConnection(cs.ConnectionString))
        {
            await connection.OpenAsync();
            var root = FindRoot();
            var sql = (await File.ReadAllTextAsync(Path.Combine(root, "abarrotes_control.sql"))).Replace("abarrotes_control", name);
            await new MySqlCommand(sql, connection).ExecuteNonQueryAsync();
        }
        cs.Database = name;
        ConnectionString = cs.ConnectionString;
        Environment.SetEnvironmentVariable("ConnectionStrings__ConnectionMySql", ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__Key", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        Environment.SetEnvironmentVariable("Jwt__Issuer", "AbarrotesControl");
        Environment.SetEnvironmentVariable("Jwt__Audience", "AbarrotesControl.Web");
        var results = Path.Combine(FindRoot(), "TestResults");
        Directory.CreateDirectory(results);
        await File.WriteAllTextAsync(Path.Combine(results, "runtime.local.json"), JsonSerializer.Serialize(new {
            connectionString = ConnectionString, password = Password, jwtKey = Environment.GetEnvironmentVariable("Jwt__Key")
        }));
        await using (var db = Db())
        {
            var hash = PasswordService.Hash(Password);
            foreach (var role in new[] { "Administrador", "Almacen", "Vendedor" })
                db.Usuarios.Add(new Usuario { Nombre = role, Email = role.ToLowerInvariant() + "@test.local", PasswordHash = hash, Rol = role, Activo = true });
            await db.SaveChangesAsync();
            CategoriaId = await db.Categorias.Select(x => x.Id).FirstAsync();
            ProveedorId = await db.Proveedores.Select(x => x.Id).FirstAsync();
        }
        Factory = new WebApplicationFactory<Program>();
        Anonymous = Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Admin = await Login("Administrador"); Almacen = await Login("Almacen"); Vendedor = await Login("Vendedor");
    }
    public static string FindRoot()
    {
        var path = new DirectoryInfo(AppContext.BaseDirectory);
        while (path is not null && !File.Exists(Path.Combine(path.FullName, "abarrotes_control.sql"))) path = path.Parent;
        return path?.FullName ?? throw new InvalidOperationException("No se encontró la raíz.");
    }
    public AbarrotesControlContext Db() => new(new DbContextOptionsBuilder<AbarrotesControlContext>()
        .UseMySql(ConnectionString, new MySqlServerVersion(new Version(8, 0, 36))).Options);
    public async Task<HttpClient> Login(string role)
    {
        var client = Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = role.ToLowerInvariant() + "@test.local", password = Password });
        response.EnsureSuccessStatusCode();
        var data = await Data(response);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", data.GetProperty("token").GetString());
        return client;
    }
    public static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(response.IsSuccessStatusCode, json.ToString());
        return json.GetProperty("data");
    }
    public async Task<int> Product(int stock = 0, DateOnly? expiry = null)
    {
        var response = await Admin.PostAsJsonAsync("/api/productos", new { nombre = "Producto " + Guid.NewGuid(), categoriaId = CategoriaId, precioVenta = 10.50m, stockMinimo = 3, fechaVencimiento = (DateOnly?)null });
        var id = (await Data(response)).GetProperty("id").GetInt32();
        if (stock > 0) await Data(await Almacen.PostAsJsonAsync("/api/entradas", new { proveedorId = ProveedorId, fechaEntrada = DateOnly.FromDateTime(DateTime.Today), detalles = new[] { new { productoId = id, cantidad = stock, costoUnitario = 6m } } }));
        if (expiry.HasValue) { await using var db = Db(); await db.Productos.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.FechaVencimiento, expiry)); }
        return id;
    }
    public Task DisposeAsync()
    {
        Admin?.Dispose(); Almacen?.Dispose(); Vendedor?.Dispose(); Anonymous?.Dispose(); Factory?.Dispose();
        // Se conserva la base aislada para auditoría; nunca se borra una base del usuario.
        return Task.CompletedTask;
    }
}
