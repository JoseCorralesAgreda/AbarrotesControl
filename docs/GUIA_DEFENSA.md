# Guía de Defensa - AbarrotesControl

## 1. Resumen ejecutivo del sistema

**AbarrotesControl** digitaliza el inventario de una tienda de abarrotes reemplazando el control manual en cuadernos por una API REST en ASP.NET Core 10 (.NET 10) + MySQL 8 (Database First) + EF Core 9 + interfaz web en `wwwroot`.

Implementa los **8 casos de uso** (`CU-01` a `CU-08`), las **19 reglas de negocio** (`RN-01` a `RN-19`) y los **5 métodos HTTP** (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`) con trazabilidad transaccional e inmutabilidad histórica.

## 2. Arquitectura y decisiones técnicas clave para explicar al docente

1. **Arquitectura en 4 capas con dependencias hacia el núcleo**:
   - `AbarrotesControl.Core`: 10 entidades (`BaseEntity` + dominio), DTOs, `ErrorResponse`, `BusinessException` e interfaces de repositorio. No depende de ninguna otra capa.
   - `AbarrotesControl.Infrastructure`: `AbarrotesControlContext` (con protección de inmutabilidad en `SaveChangesAsync`), configuraciones Fluent API por tabla, repositorios concretos (con transacciones explícitas y bloqueos `FOR UPDATE`) y perfiles `AutoMapper`.
   - `AbarrotesControl.Services`: reglas de negocio, validadores `FluentValidation`, `PasswordService` (PBKDF2-SHA256 con 600,000 iteraciones y sal aleatoria de 16 bytes) y `PatchFields` (distingue omitido vs `null`).
   - `AbarrotesControl.Api`: controladores delgados, autenticación JWT Bearer (HS256 + validación de `version_sesion`), autorización por roles (`Administrador`, `Almacen`, `Vendedor`), `ExceptionHandlingMiddleware`, `ModelStateValidationFilter`, Swagger/OpenAPI y frontend HTML/CSS/JS en `wwwroot`.
2. **Database First**: el esquema oficial está en `abarrotes_control.sql` y `database/001_completar_esquema.sql` (con restricciones `CHECK`, índices y `version_sesion`), sin migraciones automáticas ni `EnsureCreated`.
3. **Semántica real de los 5 métodos HTTP**:
   - `GET`: lectura y filtros/paginación.
   - `POST`: alta de recursos (`201 Created` + `Location`).
   - `PUT`: reemplazo completo de todos los campos editables (`[JsonRequired]` fuerza rechazo `400` si falta un campo).
   - `PATCH`: actualización parcial usando `JsonElement` (`PatchProductoDto` / `PatchUsuarioDto`) para distinguir propiedad omitida (`Undefined`) de `null` explícito. Solo `fechaVencimiento` acepta `null` para borrarse. `UnmappedMemberHandling = Disallow` impide enviar `stockActual` u otros campos prohibidos.
   - `DELETE`: baja lógica (`activo = false`) en productos y usuarios (`204 No Content`), conservando el historial.
4. **Integridad transaccional y concurrencia**:
   - Entradas (`EntradaRepository`), ventas (`VentaRepository`) y ajustes (`InventarioRepository`) actualizan `productos.stock_actual` y crean su registro en `movimientos_stock` dentro de la misma transacción.
   - Ventas, ajustes y edición de usuarios emplean `SELECT ... FOR UPDATE` en orden determinístico por `id` para evitar condiciones de carrera (stock negativo o desactivar al último administrador).
   - Los registros históricos (`entradas_mercaderia`, `detalle_entrada`, `ventas`, `detalle_venta`, `ajustes_stock`, `movimientos_stock`) no exponen `PUT`/`PATCH`/`DELETE` (`405 Method Not Allowed`) y están protegidos en `AbarrotesControlContext.SaveChangesAsync`.

## 3. Recorrido en vivo recomendado (10–12 minutos)

1. **CU-01 (Seguridad y roles)**:
   - Mostrar petición sin token -> `401` (`ErrorResponse`).
   - Iniciar sesión como `Administrador` en la web (`http://localhost:5171/`).
2. **CU-02 (5 métodos HTTP en Productos)**:
   - `POST`: crear producto nuevo (stock inicial = `0`, RN-05).
   - `PUT`: editar todos los campos desde "Editar producto".
   - `PATCH`: cambiar únicamente el precio (`{"precioVenta": 15}`) sin alterar los demás datos ni el stock.
   - Mostrar rechazo `400` al intentar enviar `stockActual` o `PUT` incompleto.
3. **CU-03 (Entradas de mercadería)**:
   - Cerrar sesión e ingresar como `Almacen` (notar que la pestaña "Usuarios" desaparece y backend exige rol `Almacen`).
   - Registrar entrada de 20 unidades; consultar el detalle y verificar stock = 20.
4. **CU-04 y CU-05 (Ventas, precios vigentes, stock y alertas)**:
   - Ingresar como `Vendedor`. Registrar venta de 5 unidades (el servidor calcula el subtotal/total con el precio vigente = 15 -> total 75, stock = 15).
   - Intentar vender 99 unidades -> `409 Conflict` con detalle de disponible vs solicitado, sin alterar el stock.
   - Mostrar vista "Stock y alertas" con contadores y filtros.
5. **CU-07 (Ajustes de stock)**:
   - Ingresar como `Almacen`. Registrar ajuste `ROTURA` por `-2` con motivo -> stock resultante `13`.
   - Intentar ajuste `-999` -> `409 Conflict` sin stock negativo.
6. **CU-08 (Trazabilidad completa e inmutabilidad)**:
   - Ingresar como `Administrador`. Filtrar "Historial de movimientos" por el producto de prueba.
   - Mostrar los 3 movimientos (`+20` ENTRADA, `-5` VENTA, `-2` AJUSTE), responsables y `stock_resultante`.
   - Mostrar que `DELETE /api/movimientos/{id}` responde `405 Method Not Allowed`.
7. **CU-06 (Usuarios y baja lógica)**:
   - Crear un usuario, editarlo (`PUT`), desactivarlo (`DELETE` lógico) e intentar desactivar al único administrador (`409 Conflict`).
   - Desactivar lógicamente el producto de prueba (`DELETE`) y confirmar que sigue visible en el historial histórico.
8. **Evidencia técnica**: mostrar Swagger (`/swagger`), pruebas automatizadas (`dotnet test` + Postman; Playwright pendiente por navegador) y la matriz de trazabilidad.

## 4. Preguntas frecuentes de defensa

- **¿Por qué `stock_actual` está en `productos` si existe `movimientos_stock`?** Es una desnormalización controlada y documentada en el DER para consultas de stock por índice sin sumar todo el historial en cada venta; su consistencia se garantiza mediante transacciones con bloqueo `FOR UPDATE` y `stock_resultante` en cada movimiento.
- **¿Cómo funciona `referencia_id` en `movimientos_stock`?** Es una referencia polimórfica que, combinada con `tipo` (`ENTRADA`, `VENTA`, `AJUSTE`), apunta al `id` de la tabla origen generado en la misma transacción.
- **¿Cómo se invalida un JWT al cerrar sesión o desactivar un usuario?** Cada usuario tiene `version_sesion` en MySQL; el evento `OnTokenValidated` de `JwtBearerEvents` compara el claim `version` y `activo` contra la base de datos en cada petición.
- **¿Cómo maneja `PATCH` la diferencia entre campo omitido y `null`?** Los DTOs de `PATCH` usan `JsonElement` por propiedad y `PatchFields.Value(...)`: `JsonValueKind.Undefined` conserva el valor actual en BD, `JsonValueKind.Null` solo se permite en `fechaVencimiento` para borrar la fecha.


## 5. Archivos y métodos exactos para la defensa

| CU | Controlador (ruta desde raíz) y métodos | Servicio y repositorio |
|---|---|---|
| CU-01 | `AbarrotesControl.Api/Controllers/AuthController.cs`: Login, Logout, Me | `AbarrotesControl.Services/Services/AuthService.cs`: LoginAsync, LogoutAsync, ValidateSessionAsync; `AbarrotesControl.Infrastructure/Repositories/UsuarioRepository.cs` |
| CU-02 | `AbarrotesControl.Api/Controllers/ProductosController.cs`: GetAll, GetById, Post, Put, Patch, Delete | `AbarrotesControl.Services/Services/ProductoService.cs`: InsertAsync, UpdateAsync, PatchAsync, DeleteAsync; `AbarrotesControl.Infrastructure/Repositories/ProductoRepository.cs`: EditAsync |
| CU-03 | `AbarrotesControl.Api/Controllers/EntradasController.cs`: GetAll, GetById, Post | `AbarrotesControl.Services/Services/EntradaService.cs`: InsertAsync; `AbarrotesControl.Infrastructure/Repositories/EntradaRepository.cs`: InsertAsync |
| CU-04 | `AbarrotesControl.Api/Controllers/VentasController.cs`: GetAll, GetById, Post | `AbarrotesControl.Services/Services/VentaService.cs`: InsertAsync; `AbarrotesControl.Infrastructure/Repositories/VentaRepository.cs`: InsertAsync |
| CU-05 | `AbarrotesControl.Api/Controllers/StockController.cs`: GetAll, GetById; `AlertasController.cs`: GetAll (misma carpeta) | `AbarrotesControl.Services/Services/StockService.cs`; `AbarrotesControl.Infrastructure/Repositories/StockRepository.cs` |
| CU-06 | `AbarrotesControl.Api/Controllers/UsuariosController.cs`: GetAll, GetById, Post, Put, Patch, Delete | `AbarrotesControl.Services/Services/UsuarioService.cs`; `AbarrotesControl.Infrastructure/Repositories/UsuarioRepository.cs`: UpdateAsync |
| CU-07 | `AbarrotesControl.Api/Controllers/AjustesController.cs`: GetAll, GetById, Post | `AbarrotesControl.Services/Services/InventarioService.cs`; `AbarrotesControl.Infrastructure/Repositories/InventarioRepository.cs`: InsertAsync |
| CU-08 | `AbarrotesControl.Api/Controllers/MovimientosController.cs`: GetAll, GetById | `AbarrotesControl.Services/Services/InventarioService.cs`; `AbarrotesControl.Infrastructure/Repositories/InventarioRepository.cs`: GetMovimientosAsync, GetMovimientoAsync |

Los cinco atributos están explícitamente en ProductosController y UsuariosController: `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpPatch]`, `[HttpDelete]`. DTOs separados en `AbarrotesControl.Core/DTOs/CrearProductoDto.cs`, `ActualizarProductoDto.cs`, `PatchProductoDto.cs` y `UsuarioDtos.cs`.

Prueba integral exacta: `AbarrotesControl.Tests/ApiIntegrationTests.cs`, método `Aceptacion_Inventario_20_5_2_Persistencia_Historial`. Esta prueba usa precio 14 (total 70); la demostración manual anterior usa precio 15 (total 75). Ambas terminan con stock 13.

Antes de defender: inicializar una cuenta válida con `scripts/Crear-Administrador.ps1`, iniciar con `dotnet run --project AbarrotesControl.Api --launch-profile http` y comprobar manualmente los recorridos web. No presentar las pruebas visuales como aprobadas: están pendientes por ausencia de navegador. Resultados medidos: 39 pruebas .NET, 158 aserciones Postman y 72 comprobaciones HTTP aprobadas.
