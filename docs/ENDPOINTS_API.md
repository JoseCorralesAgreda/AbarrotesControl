# Endpoints de la API - AbarrotesControl

Todas las rutas bajo `/api/*` requieren cabecera `Authorization: Bearer <TOKEN>` salvo `POST /api/auth/login`.
Las respuestas exitosas utilizan `ApiResponse<T>` (`{ "data": ... }`) y los errores `ErrorResponse` (`{ "status", "title", "message", "errors", "traceId" }`).

## 1. Autenticación (`CU-01`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `POST` | `/api/auth/login` | Público (límite 20 req/min por IP) | `200`, `400`, `401`, `429` | Valida correo/contraseña (PBKDF2-SHA256) y emite JWT HS256. |
| `POST` | `/api/auth/logout` | Autenticado | `204`, `401` | Incrementa `version_sesion` e invalida todas las sesiones activas de la cuenta. |
| `GET` | `/api/auth/me` | Autenticado | `200`, `401` | Devuelve el perfil actual (`UsuarioDto`, sin `passwordHash`). |

## 2. Catálogos y Productos (`CU-02`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/categorias` | Autenticado | `200`, `401` | Lista todas las categorías disponibles. |
| `GET` | `/api/productos` | Autenticado | `200`, `400`, `401` | Lista productos con filtros opcionales `nombre`, `categoriaId`, `activo`. |
| `GET` | `/api/productos/{id}` | Autenticado | `200`, `400`, `401`, `404` | Consulta un producto por ID (`id > 0`). |
| `POST` | `/api/productos` | `Administrador` | `201`, `400`, `401`, `403`, `404`, `409` | Crea producto con `stockActual = 0` y `activo = true`. |
| `PUT` | `/api/productos/{id}` | `Administrador` | `200`, `400`, `401`, `403`, `404`, `409` | Reemplaza todos los campos editables (`nombre`, `categoriaId`, `precioVenta`, `stockMinimo`, `fechaVencimiento`, `activo`). Protege `stockActual`. |
| `PATCH` | `/api/productos/{id}` | `Administrador` | `200`, `400`, `401`, `403`, `404`, `409` | Actualiza únicamente los campos enviados. `{}` conserva todo; `{"fechaVencimiento": null}` limpia la fecha; otros campos no admiten `null`. |
| `DELETE` | `/api/productos/{id}` | `Administrador` | `204`, `400`, `401`, `403`, `404` | Desactivación lógica (`activo = false`), conservando historial. |

## 3. Proveedores y Entradas de Mercadería (`CU-03`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/proveedores` | `Administrador`, `Almacen` | `200`, `401`, `403` | Lista proveedores activos. |
| `GET` | `/api/entradas` | `Administrador`, `Almacen` | `200`, `401`, `403` | Lista las últimas 100 entradas (orden descendente). |
| `GET` | `/api/entradas/{id}` | `Administrador`, `Almacen` | `200`, `400`, `401`, `403`, `404` | Consulta entrada con su detalle y stock actual. |
| `POST` | `/api/entradas` | `Almacen` | `201`, `400`, `401`, `403`, `404` | Registra entrada, suma stock de forma transaccional y crea movimientos `ENTRADA`. `PUT`/`PATCH`/`DELETE` responden `405` (RN-10). |

## 4. Ventas (`CU-04`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/ventas` | `Administrador`, `Vendedor` | `200`, `400`, `401`, `403` | Lista las últimas 50 ventas con filtro opcional `desde`/`hasta`. |
| `GET` | `/api/ventas/{id}` | `Administrador`, `Vendedor` | `200`, `400`, `401`, `403`, `404` | Consulta comprobante de venta con detalle y alertas resultantes. |
| `POST` | `/api/ventas` | `Vendedor` | `201`, `400`, `401`, `403`, `404`, `409` | Calcula precios vigentes en servidor, bloquea filas (`FOR UPDATE`), descuenta stock atómicamente y genera movimientos `VENTA`. `PUT`/`PATCH`/`DELETE` responden `405` (RN-17). |

## 5. Stock y Alertas (`CU-05`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/stock` | Autenticado | `200`, `400`, `401`, `404` | Consulta stock de productos activos; filtros opcionales `categoriaId`, `buscar`, `soloAlertas`. |
| `GET` | `/api/stock/{productoId}` | Autenticado | `200`, `400`, `401`, `404` | Consulta stock y alertas de un producto activo. |
| `GET` | `/api/alertas` | Autenticado | `200`, `400`, `401` | Devuelve contadores y lista de alertas; filtro opcional `tipo` (`SIN_STOCK`, `STOCK_BAJO`, `POR_VENCER`, `VENCIDO`). |

## 6. Usuarios (`CU-06`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/usuarios` | `Administrador` | `200`, `401`, `403` | Lista usuarios sin exponer `passwordHash`. |
| `GET` | `/api/usuarios/{id}` | `Administrador` | `200`, `400`, `401`, `403`, `404` | Consulta un usuario por ID. |
| `POST` | `/api/usuarios` | `Administrador` | `201`, `400`, `401`, `403`, `409` | Crea usuario con hash PBKDF2 y política de contraseña fuerte (12–128 chars, mayúscula, minúscula, dígito, símbolo). |
| `PUT` | `/api/usuarios/{id}` | `Administrador` | `200`, `400`, `401`, `403`, `404`, `409` | Reemplaza `nombre`, `email`, `rol` y `activo`. Incrementa `version_sesion` y protege al último administrador activo (`409`). |
| `PATCH` | `/api/usuarios/{id}` | `Administrador` | `200`, `400`, `401`, `403`, `404`, `409` | Actualiza parcialmente campos enviados o contraseña (`password`), invalidando sesiones previas. |
| `DELETE` | `/api/usuarios/{id}` | `Administrador` | `204`, `400`, `401`, `403`, `404`, `409` | Desactivación lógica (`activo = false`), impidiendo desactivar al último administrador activo (`409`). |

## 7. Ajustes de Stock (`CU-07`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/ajustes` | `Almacen` | `200`, `401`, `403` | Lista los últimos 100 ajustes con `stockResultante`. |
| `GET` | `/api/ajustes/{id}` | `Almacen` | `200`, `400`, `401`, `403`, `404` | Consulta un ajuste por ID. |
| `POST` | `/api/ajustes` | `Almacen` | `201`, `400`, `401`, `403`, `404`, `409` | Registra ajuste (`PERDIDA`, `ROTURA`, `VENCIMIENTO` negativos; `CORRECCION` +/-) en transacción con `FOR UPDATE` y movimiento `AJUSTE`. `PUT`/`PATCH`/`DELETE` responden `405`. |

## 8. Historial de Movimientos (`CU-08`)

| Método | Ruta | Roles permitidos | Respuestas | Descripción |
|---|---|---|---|---|
| `GET` | `/api/movimientos` | `Administrador` | `200`, `400`, `401`, `403` | Consulta paginada (`pagina`, `tamano` 1–100) con filtros `productoId`, `usuarioId`, `tipo`, `desde`, `hasta`, `ascendente`. |
| `GET` | `/api/movimientos/{id}` | `Administrador` | `200`, `400`, `401`, `403`, `404` | Consulta un movimiento específico por ID. `PUT`/`PATCH`/`DELETE` responden `405`. |

## Evidencia actual (2026-11-29)

Las rutas de esta tabla se contrastaron con OpenAPI local y las suites HTTP/MySQL. GET, POST, PUT, PATCH y DELETE de productos y usuarios están verificados. Swagger: `http://localhost:5171/swagger`; documento: `http://localhost:5171/openapi/v1.json`. Véase [RESULTADOS_PRUEBAS.md](RESULTADOS_PRUEBAS.md) para distinguir pruebas API de la comprobación visual pendiente.
