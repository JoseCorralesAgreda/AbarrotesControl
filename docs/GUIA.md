# Guía de instalación y defensa de AbarrotesControl

## Objetivo y arquitectura

Gestionar el inventario de una tienda: CU-01 iniciar sesión, CU-02 productos, CU-03 entradas, CU-04 ventas, CU-05 stock y alertas, CU-06 usuarios, CU-07 ajustes y CU-08 movimientos. No incluye facturación, contabilidad ni pagos.

| Capa | Responsabilidad |
|---|---|
| `AbarrotesControl.Core` | Diez entidades, DTOs, interfaces de repositorios y excepciones |
| `AbarrotesControl.Infrastructure` | EF Core 9, Pomelo/MySQL, configuraciones por entidad, AutoMapper y transacciones |
| `AbarrotesControl.Services` | Servicios, reglas, FluentValidation y hashing |
| `AbarrotesControl.Api` | ASP.NET Core 10, controladores, JWT, autorización, Swagger, middleware y frontend HTML/CSS/JS |
| `AbarrotesControl.Tests` | xUnit y pruebas HTTP/MySQL |

Se conserva Repository, inyección de dependencias y servicios asíncronos. Los controladores no acceden al DbContext. **Database First**: el SQL es la fuente de verdad; no se usa `EnsureCreated` ni migraciones automáticas en producción.

## Instalación

Requisitos: SDK .NET 10, MySQL 8.0.16 o superior y cliente MySQL. Node.js/Chromium se usan solo para pruebas del frontend; los scripts Windows requieren PowerShell 7.

Desde la raíz:

```sh
dotnet restore
dotnet build
```

En el cliente MySQL, ubicado en la raíz del proyecto:

```sql
SOURCE abarrotes_control.sql;
USE abarrotes_control;
SOURCE database/001_completar_esquema.sql;
```

El primer script crea tablas ausentes y catálogos iniciales. El segundo agrega `usuarios.version_sesion` y restricciones ausentes sin borrar registros. Si un CHECK encuentra datos anteriores inválidos, revisar los registros antes de reintentar. Hacer respaldo antes de actualizar una instalación existente. Los scripts no contienen contraseñas semilla.

Configurar secretos locales, sustituyendo los marcadores por valores propios:

```sh
dotnet user-secrets set "ConnectionStrings:ConnectionMySql" "Server=localhost;Port=3306;Database=abarrotes_control;User=SU_USUARIO;Password=SU_SECRETO;" --project AbarrotesControl.Api
dotnet user-secrets set "Jwt:Key" "SU_CLAVE_ALEATORIA_DE_AL_MENOS_32_BYTES" --project AbarrotesControl.Api
dotnet user-secrets set "Bootstrap:Email" "administrador@su-tienda.local" --project AbarrotesControl.Api
dotnet user-secrets set "Bootstrap:Password" "SU_CONTRASEÑA_SEGURA" --project AbarrotesControl.Api
dotnet run --project AbarrotesControl.Api --launch-profile http -- --crear-admin
dotnet user-secrets remove "Bootstrap:Password" --project AbarrotesControl.Api
dotnet run --project AbarrotesControl.Api --launch-profile http
```

`--crear-admin` es un comando local, no un endpoint de registro público. Crea un administrador con hash PBKDF2 y rechaza correos duplicados. Requiere contraseña de 12–128 caracteres con mayúscula, minúscula, número y símbolo. Crear Almacen/Vendedor desde Usuarios. Las cuentas anteriores con hashes ficticios necesitan una nueva contraseña asignada por un administrador; no se acepta texto plano.

Aplicación: **http://localhost:5171/**. Swagger: **http://localhost:5171/swagger**. OpenAPI: **http://localhost:5171/openapi/v1.json**.

Para HTTPS:

```sh
dotnet dev-certs https --trust
dotnet run --project AbarrotesControl.Api --launch-profile https
```

URL HTTPS: `https://localhost:7091`.

## Variables de entorno

| Variable | Uso |
|---|---|
| `ConnectionStrings__ConnectionMySql` | Conexión MySQL |
| `Jwt__Key` | Clave de firma de al menos 32 bytes; obligatoria al iniciar |
| `Jwt__Issuer` | Predeterminado `AbarrotesControl` |
| `Jwt__Audience` | Predeterminado `AbarrotesControl.Web` |
| `Jwt__Minutos` | Duración de sesión; 60 por defecto |
| `Alertas__DiasVencimiento` | Ventana de vencimiento; 15 por defecto |
| `Bootstrap__Nombre`, `Bootstrap__Email`, `Bootstrap__Password` | Alta administrativa local |
| `AutoMapper__LicenseKey` | Licencia si corresponde a su uso de AutoMapper 15 |
| `ASPNETCORE_ENVIRONMENT` | Development habilita Swagger; Production para desplegar |
| `ASPNETCORE_URLS` | Direcciones de escucha |
| `ABARROTES_TEST_MYSQL` | Conexión con permiso para crear una base aislada |

No publicar `.env`, `*.local.json`, respaldos locales ni resultados con tokens. En producción usar gestor de secretos, HTTPS y privilegios mínimos de MySQL; para conexiones remotas validar certificados con `SslMode=VerifyFull`. Configurar la licencia de AutoMapper aplicable antes de distribuir fuera del desarrollo.

## Autenticación y roles

Login devuelve `{data:{token,expira,usuario}}`; enviar `Authorization: Bearer TOKEN`. El navegador usa `sessionStorage`, verifica `/api/auth/me` y vuelve al login al expirar. El servidor valida firma HS256, emisor, destinatario, expiración, cuenta activa y versión de sesión. Cerrar sesión invalida todas las sesiones de la cuenta; cambiar datos, contraseña, rol o estado también las invalida. Login limita a 20 intentos por IP y minuto.

| Operación | Administrador | Almacen | Vendedor |
|---|:---:|:---:|:---:|
| Consultar productos, categorías, stock y alertas | Sí | Sí | Sí |
| Gestionar productos | Sí | No | No |
| Consultar proveedores y entradas | Sí | Sí | No |
| Registrar entradas | No | Sí | No |
| Consultar ventas | Sí | No | Sí |
| Registrar ventas | No | No | Sí |
| Gestionar usuarios | Sí | No | No |
| Registrar/consultar ajustes | No | Sí | No |
| Consultar movimientos | Sí | No | No |

El administrador consulta los ajustes a través del historial de movimientos. Los permisos se exigen en el backend; ocultar pantallas solo mejora la experiencia.

## Métodos HTTP

| Método | Ejemplo | Resultado |
|---|---|---|
| GET | `/api/productos/1` | Consulta, 200 |
| POST | `/api/productos` | Alta, 201 y Location |
| PUT | `/api/productos/1` | Reemplazo de todos los campos editables, 200 |
| PATCH | `/api/productos/1` con `{"precioVenta":15}` | Solo cambia precio, 200 |
| DELETE | `/api/productos/1` | Desactivación lógica, 204 |

POST producto:

```json
{"nombre":"Arroz 1 kg","categoriaId":1,"precioVenta":12.5,"stockMinimo":5,"fechaVencimiento":null}
```

PUT producto exige todos estos campos:

```json
{"nombre":"Arroz 1 kg","categoriaId":1,"precioVenta":15,"stockMinimo":5,"fechaVencimiento":null,"activo":true}
```

PATCH `{"fechaVencimiento":null}` elimina la fecha; `{}` conserva todo. Los otros campos no admiten null. Se rechazan campos no declarados, incluido `stockActual`. El stock cambia únicamente mediante movimientos. PUT usuario reemplaza nombre, email, rol y activo. La contraseña es una operación independiente por PATCH y nunca aparece en las respuestas de lectura.

Éxitos: `ApiResponse<T>` con `data`; errores: `ErrorResponse` con `status`, `title`, `message`, `errors`, `traceId`. Códigos: 200, 201, 204, 400, 401, 403, 404, 409 y 500; también 405 para métodos inexistentes y 429 por frecuencia. No se exponen trazas ni detalles internos de conexión.

La tabla completa está en [ENDPOINTS.md](ENDPOINTS.md); las reglas y matriz están en [TRAZABILIDAD.md](TRAZABILIDAD.md).

## Consultas

- Productos: `nombre`, `categoriaId`, `activo`.
- Stock: `buscar`, `categoriaId`, `soloAlertas`; alertas: `tipo`.
- Ventas: `desde`/`hasta` por día, últimas 50. Entradas y ajustes: últimos 100.
- Movimientos: `productoId`, `usuarioId`, `tipo`, `desde`, `hasta`, `ascendente`, `pagina`, `tamano` (1–100; 25 por defecto). Fechas inclusivas; para un día completo indicar `hasta=AAAA-MM-DDT23:59:59`. Fecha e id determinan el orden.

## Modelo de datos

```mermaid
erDiagram
    usuarios ||--o{ productos : crea
    categorias ||--o{ productos : clasifica
    proveedores ||--o{ entradas_mercaderia : suministra
    usuarios ||--o{ entradas_mercaderia : registra
    entradas_mercaderia ||--|{ detalle_entrada : contiene
    productos ||--o{ detalle_entrada : recibe
    usuarios ||--o{ ventas : registra
    ventas ||--|{ detalle_venta : contiene
    productos ||--o{ detalle_venta : vende
    usuarios ||--o{ ajustes_stock : registra
    productos ||--o{ ajustes_stock : ajusta
    usuarios ||--o{ movimientos_stock : responsable
    productos ||--o{ movimientos_stock : historial
```

Diez tablas con FK RESTRICT, índices, nombre de producto/categoría y correo únicos, y producto único por detalle. Precios/costos: decimal(10,2); totales/subtotales: decimal(12,2). `referencia_id` es polimórfico: junto con `tipo` identifica entrada/venta/ajuste; los repositorios lo generan dentro de la misma transacción. No puede declararse una FK única a tres tablas. Stock actual es una desnormalización deliberada; stock resultante conserva la instantánea histórica.

## Pruebas y Postman

```sh
dotnet restore
dotnet build
dotnet test
```

Sin conexión de pruebas, xUnit marca omitidas las integraciones; no equivale a verificarlas. Para ejecutarlas:

```powershell
$env:ABARROTES_TEST_MYSQL = 'Server=localhost;Database=abarrotes_control;User=SU_USUARIO;Password=SU_SECRETO;'
pwsh -NoProfile -File scripts/Probar.ps1
```

Cada ejecución crea `abarrotes_test_<GUID>` con el SQL real y conserva la base para inspección. Nunca reutiliza ni borra la base indicada por el usuario. Resultados: `TestResults/resultados.trx`.

Después de la suite MySQL, iniciar la API de pruebas en una terminal:

```powershell
pwsh -NoProfile -File scripts/Servidor-Pruebas.ps1
```

En otra terminal:

```powershell
pwsh -NoProfile -File scripts/Postman-Pruebas.ps1
npm.cmd ci
npx.cmd playwright install chromium
npm.cmd run test:e2e
```

La configuración temporal queda en `TestResults/runtime.local.json`, excluida de Git. No compartir ese archivo ni reportes crudos de Postman: contienen tokens de pruebas. Las pruebas web usan API y MySQL reales.

Importar `postman/AbarrotesControl.postman_collection.json` y `postman/Local.postman_environment.json`. Configurar localmente `baseUrl`, `adminEmail`, `almacenEmail`, `vendedorEmail`, `password`; ejecutar las ocho carpetas en orden. La colección emplea una contraseña común solo para las cuentas de demostración, captura tokens/ids automáticamente e incluye escenarios de error. No ejecutarla sobre producción.

Swagger permite iniciar sesión, copiar el token en Authorize y ejecutar los endpoints. Incluye DTOs, esquemas de respuestas, ejemplos y semántica de PATCH.

## Despliegue y límites

```sh
dotnet publish AbarrotesControl.Api -c Release -o artifacts/publish
```

Aplicar SQL con una cuenta de mantenimiento, configurar secretos, HTTPS y ejecutar `dotnet AbarrotesControl.Api.dll` en el servidor. Mantener la misma clave JWT entre instancias. No se efectuó despliegue público ni push/merge a master.

El modelo original tiene vencimiento por producto, no por lote. No se inventan movimientos anteriores que nunca fueron registrados. Todas las nuevas operaciones generan su movimiento. Los listados de entradas/ventas/ajustes tienen los límites indicados; movimientos permite paginar todo el historial. La paginación por desplazamiento puede cambiar al ingresar nuevos registros. Un administrador con acceso SQL directo puede modificar tablas: limitar esas credenciales; la API y el DbContext protegen los históricos.

## Demostración recomendada

1. Administrador: login, crear Almacen/Vendedor, crear producto (stock 0), editar con PUT y cambiar precio con PATCH.
2. Almacen: entrada de 10 unidades; consultar detalle y stock 10.
3. Vendedor: venta de 2 unidades; comprobar total y stock 8. Intentar vender 99: 409, sin cambios.
4. Almacen: ajuste ROTURA -1 con motivo; stock 7. Intentar ajuste -99: conflicto sin cambios.
5. Administrador: filtrar movimientos por producto; comprobar +10, -2, -1, responsables y referencias.
6. Mostrar alertas, desactivar producto con DELETE y comprobar que el historial sigue disponible.
7. Mostrar 401 sin token, 403 por rol, rechazo del último administrador y diferencias entre PUT incompleto y PATCH parcial.
8. Abrir Swagger, colección Postman, pruebas y matriz de trazabilidad.
