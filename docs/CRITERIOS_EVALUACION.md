# Verificación de criterios de evaluación

Revisión: 2026-11-30. Azure y despliegue quedan pendientes por indicación del usuario.

| Criterio | Estado | Evidencia en el proyecto |
|---|---|---|
| Database-First | Implementado | [Esquema SQL](../abarrotes_control.sql), [actualización SQL](../database/001_completar_esquema.sql) y [DbContext](../AbarrotesControl.Infrastructure/Data/AbarrotesControlContext.cs). La base se crea desde SQL; el contexto mapea las tablas existentes. No se ejecutan migraciones ni EnsureCreated. |
| UserConfiguration | Implementado como UsuarioConfiguration | [Configuración de Usuario](../AbarrotesControl.Infrastructure/Data/Configurations/UsuarioConfiguration.cs): tabla, clave primaria, columnas, longitudes, correo único y versión de sesión. Se aplica mediante ApplyConfigurationsFromAssembly en el contexto. Es el equivalente con nombre en español. |
| DTOs | Implementado | [DTOs de Core](../AbarrotesControl.Core/DTOs): contratos separados para entrada, salida, edición y filtros. UsuarioDto no expone el hash de contraseña. |
| AutoMapper | Implementado | [Perfiles](../AbarrotesControl.Infrastructure/Mappings), registrados en [Program.cs](../AbarrotesControl.Api/Program.cs). Conversión DTO/entidad utilizada por los controladores de productos, entradas, catálogos y servicios de ventas/stock. |
| Cuatro capas: API, Services, Infrastructure, Core | Implementado | [API](../AbarrotesControl.Api): HTTP, autenticación y composición; [Services](../AbarrotesControl.Services): casos de uso y validación; [Infrastructure](../AbarrotesControl.Infrastructure): EF, Dapper, repositorios y mapeos; [Core](../AbarrotesControl.Core): entidades, DTOs, interfaces y excepciones. |
| FluentValidation de parámetros de entrada | Implementado | [Validadores](../AbarrotesControl.Services/Validators): IDs, productos, cantidades, entradas, ventas, usuarios, contraseñas, ajustes y filtros. [RequestValidation](../AbarrotesControl.Api/Filters/RequestValidation.cs) y los servicios ejecutan la validación. |
| Validación de reglas de negocio | Implementado | [Servicios](../AbarrotesControl.Services/Services) y [repositorios](../AbarrotesControl.Infrastructure/Repositories): productos/proveedores activos, duplicados, vencimientos, stock suficiente, permisos y último administrador. Los controles de concurrencia se ejecutan dentro de las transacciones de escritura. |
| Reglas de negocio | Implementado y probado | Stock inicial cero, entradas suman, ventas descuentan, ajustes justificados sin stock negativo, históricos inmutables, desactivación lógica y revocación de sesiones. [Pruebas unitarias](../AbarrotesControl.Tests/ReglasTests.cs) e [integraciones](../AbarrotesControl.Tests/ApiIntegrationTests.cs). |
| Estandarización JSON: ApiResponse | Implementado | [ApiResponse&lt;T&gt;](../AbarrotesControl.Api/Response/ApiResponse.cs) envuelve las respuestas exitosas con `data`. [ErrorResponse](../AbarrotesControl.Core/CustomEntities/ErrorResponse.cs) estandariza errores con `status`, `title`, `message`, `errors` y `traceId`. Los 204 no tienen cuerpo. |
| Patrón Repositorio | Implementado | [Interfaces en Core](../AbarrotesControl.Core/Interfaces) e [implementaciones en Infrastructure](../AbarrotesControl.Infrastructure/Repositories), registradas por inyección de dependencias. Los controladores llaman a servicios y no consultan directamente la base. |
| Filtros de parámetros | Implementado | [QueryFilters](../AbarrotesControl.Core/QueryFilters) para productos, stock, alertas y ventas; [MovimientoFiltro](../AbarrotesControl.Core/DTOs/InventarioDtos.cs) para producto, responsable, tipo, fechas, orden y paginación. |
| Custom / Business Exceptions | Implementado | [BusinessException](../AbarrotesControl.Core/Exceptions/BusinessException.cs) con estado HTTP y detalles; [middleware](../AbarrotesControl.Api/Filters/ExceptionHandlingMiddleware.cs) convierte excepciones de negocio y validación a JSON estandarizado. |
| Dapper | **Añadido en esta revisión** | Dependencia real Dapper 2.1.66 en [Infrastructure](../AbarrotesControl.Infrastructure/AbarrotesControl.Infrastructure.csproj). [InventarioRepository](../AbarrotesControl.Infrastructure/Repositories/InventarioRepository.cs) utiliza QueryMultipleAsync y QuerySingleOrDefaultAsync para el historial y el detalle de movimientos. Valores externos parametrizados, filtros, orden estable y paginación. |
| JWT | Implementado | [JwtTokenService](../AbarrotesControl.Api/Security/JwtTokenService.cs), [AuthService](../AbarrotesControl.Services/Services/AuthService.cs) y [configuración JWT](../AbarrotesControl.Api/Program.cs): firma HS256, emisor, audiencia, expiración, roles y versión de sesión. Logout y cambios de cuenta invalidan los tokens. Clave en secretos/variables de entorno. |
| Azure | Pendiente, fuera del alcance actual | No se configuraron recursos. |
| Deploy | Pendiente, fuera del alcance actual | No se publicó la aplicación. |

## Dónde demostrar Dapper

Iniciar sesión como Administrador y abrir **Historial de movimientos**. La página llama a `GET /api/movimientos`; el controlador usa InventarioService, que valida MovimientoFiltro y llama a InventarioRepository. Allí Dapper consulta MySQL y devuelve PaginaDto de MovimientoDto. La consulta por número usa `GET /api/movimientos/{id}` y también Dapper.

Las entradas, ventas y ajustes siguen usando transacciones EF para modificar existencias y registrar movimientos. No se cambió el contrato JSON que consume la página.

Referencia de la implementación: [documentación oficial de Dapper](https://github.com/DapperLib/Dapper).

## Comprobación

La suite de MySQL aislado aprobó **41 pruebas, sin fallos ni omisiones**. Incluye una nueva integración que comprueba Dapper con producto, usuario, tipo, fechas, ambas direcciones de orden, páginas siguientes/vacías, detalle y un valor de filtro con texto SQL tratado como parámetro.

La compilación terminó con **0 errores y 0 advertencias**. Los resultados del navegador se registran en [RESULTADOS_PRUEBAS.md](RESULTADOS_PRUEBAS.md).

## Revalidación final solicitada (2026-11-30)

Se revisó nuevamente el código y se ejecutaron las suites existentes: 41 pruebas .NET/MySQL aprobadas, 0 fallos y 0 omisiones; 6 pruebas Playwright aprobadas. Aplicación local iniciada en http://localhost:5171, con HTTP 200 en la página principal y OpenAPI. Las pruebas MySQL requirieron ejecución fuera del sandbox por una restricción TLS de Windows. No fue necesario modificar código adicional.

Para la defensa: UserConfiguration corresponde a UsuarioConfiguration; Database-First utiliza scripts SQL y mapeos EF sobre el esquema existente; ApiResponse envuelve los éxitos y ErrorResponse estandariza los errores (204 sin cuerpo). Si la rúbrica exige el mismo envoltorio para éxitos y errores o evidencia de scaffolding, esos requisitos específicos deben distinguirse de lo implementado.

