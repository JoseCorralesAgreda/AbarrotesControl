# Resultados de pruebas — 2026-11-29

## Verificación final de la entrega — 2026-11-30

| Comprobación | Resultado |
|---|---|
| Compilación y suite .NET con MySQL aislado, tras incorporar Dapper | **41 aprobadas, 0 fallidas, 0 omitidas** |
| Playwright: recorrido completo repetido tras incorporar Dapper | **1 aprobado, 0 fallidos** |
| Suite de interfaz de la revisión anterior con EdgeCore instalado | **6 aprobadas, 0 fallidas** |
| Sintaxis de app.js, gestion.js y suite web | Correcta |
| Revisión de espacios y parches (`git diff --check`) | Sin errores |
| Aplicación habitual en http://localhost:5171 | HTTP 200 con la interfaz actualizada |

La revisión de criterios añadió Dapper a las consultas reales de movimientos. Su nueva integración comprueba filtros, paginación, detalle y parametrización SQL. Se repitió el recorrido completo del navegador (productos, entradas, ventas, ajustes, movimientos y usuarios) y pasó. El servidor temporal se cerró automáticamente al terminar para no bloquear la compilación. La evidencia actual de `frontend.json` corresponde a ese recorrido; las seis pruebas siguientes son el resultado de la revisión de interfaz previa.

Las seis pruebas del navegador de la revisión de interfaz verificaron:

1. Crear y editar producto, cambiar precio, entrada de 10 unidades, venta de 2, ajuste de −1, stock final 7, movimientos, alta/edición/desactivación de usuario y desactivación de producto. También se verifica el límite de cantidad de venta según el stock.
2. Vista móvil y expiración de la sesión.
3. Listado/búsqueda de entradas, detalle sin memorizar el número y limpieza del resultado cuando una entrada no existe.
4. Una sola recarga de la lista al pulsar Actualizar, y limpieza del formulario al cambiar de cuenta sin recargar la página.
5. Total del comprobante de venta y selección de usuario por nombre/correo para restablecer contraseña.
6. Todas las pantallas permitidas para Administrador, Almacén y Vendedor a 390 × 844, sin desbordamiento horizontal de la página ni errores JavaScript.

La nueva integración .NET comprueba que un producto vencido puede editarse conservando su fecha, y que asignarle otra fecha pasada sigue rechazándose. Se mantuvieron las pruebas anteriores de permisos, transacciones, concurrencia, validación y trazabilidad.

Evidencia local: `TestResults/resultados.trx`, `TestResults/frontend.json`, `TestResults/consulta-entradas.png` y `TestResults/movil-vendedor.png`. Las capturas fueron inspeccionadas. Los reportes y credenciales temporales permanecen excluidos de Git.

Las pruebas se ejecutaron en bases MySQL aisladas; no se usaron los datos comerciales para los recorridos automatizados. La prueba inicial del formulario de usuarios detectó una escritura antes de completar su carga; se corrigió el bloqueo durante la carga y la ejecución final pasó. El fallo inicial de TLS fue propio del aislamiento de Windows; las pruebas autorizadas fuera de él pasaron sin deshabilitar TLS.

La matriz de roles del proyecto se conserva. Categorías y proveedores siguen siendo catálogos inicializados por SQL, sin pantallas de administración. Para preparar una demostración, ver [Guía de uso final](GUIA_USO_FINAL.md).

## Registro histórico del 2026-11-29

Los pendientes de navegador que aparecen a continuación corresponden a la revisión anterior y quedan resueltos por la verificación del 30/11 descrita arriba. Los resultados Postman/HTTP siguientes son evidencia histórica; no se presentan como una nueva ejecución.

Rama: `proyecto-final`. Evidencia de la revisión del 29/11.

| Comprobación | Resultado | Alcance |
|---|---|---|
| `dotnet restore AbarrotesControl.slnx` | Correcto | Dependencias existentes restauradas |
| Compilación inicial y compilación de la suite ampliada | 0 errores, 0 advertencias | Solución .NET 10 |
| Suite .NET original | 36 aprobadas, 0 fallidas, 0 omitidas | MySQL real aislado |
| Suite .NET ampliada | **39 aprobadas, 0 fallidas, 0 omitidas** | 25 unitarias y 14 integraciones HTTP/MySQL |
| Postman | **75 solicitudes, 158 aserciones; 0 fallos** | Kestrel real en `127.0.0.1:5189`, sin publicación de resultados |
| `scripts/Verificar-Api.ps1` | **72 aprobadas, 0 fallidas** | HTTP real con JWT por rol; Windows PowerShell 5.1 |
| Frontend, app.js, gestion.js, styles.css | HTTP 200 | Servidor aislado, archivos servidos |
| Frontend, Swagger UI y OpenAPI habituales | HTTP 200 | `localhost:5171` |
| Login inexistente en la base habitual | HTTP 401 | Conexión MySQL y consulta de usuarios operativas |
| JavaScript | Sintaxis correcta | `node --check` sobre app.js, gestion.js y prueba web |
| Pruebas visuales Playwright | **2 pendientes de ejecución** | Sin navegador disponible; no se descargó ninguno |

## Evidencia funcional

`AbarrotesControl.Tests/ApiIntegrationTests.cs`:

- `Aceptacion_Inventario_20_5_2_Persistencia_Historial`: creación con stock 0, PUT completo, PATCH de precio conservando campos, entrada +20, venta -5 al precio de BD, rotura -2, stock 13 y alerta STOCK_BAJO, responsables autenticados, tres movimientos y conservación de históricos tras DELETE lógico.
- `Seguridad_MatrizCompleta_CambioRolRevocaToken`: consultas de los diez recursos con los tres roles, 401 sin token, 403 en altas y modificaciones no autorizadas, JWT revocado tras cambio de rol y nuevos permisos al volver a entrar.
- `CU07_Rollback_SiFallaMovimiento`: trigger temporal en base aislada provoca error después de escribir el ajuste; se conserva el stock y no persisten ajuste ni movimiento. El trigger de prueba se retira en finally.
- Pruebas previas conservadas: login incorrecto/inactivo, logout, expiración JWT, PBKDF2 con sal, PUT incompleto, PATCH omitido/null, stock protegido, productos/correos duplicados, último administrador, IDs inválidos, productos inactivos/vencidos, cantidades/fechas inválidas, stock insuficiente, filtros y paginación, cinco métodos HTTP y rutas históricas inmutables.
- Concurrencia: ocho ventas simultáneas sobre cinco unidades; cinco altas, tres conflictos, stock final cero y cinco movimientos VENTA.
- Rollback de entradas/ventas y ajuste comprobado con errores controlados; la API no devuelve el mensaje interno del trigger.

Evidencia local: `TestResults/resultados.trx`, `TestResults/postman-resultados.json`. Estos archivos están ignorados por Git; los reportes HTTP pueden contener tokens y no deben publicarse.

## Incidencias corregidas durante la verificación

1. La conexión TLS bajo el sandbox falló con credenciales de seguridad de Windows no disponibles. Repetir fuera del aislamiento, con autorización, dio todas las integraciones aprobadas. No se alteró la contraseña MySQL ni se deshabilitó TLS.
2. El script HTTP anterior no enviaba JWT. Ahora usa tokens por rol o las cuentas aisladas y funciona en PowerShell 5.1/7. Se corrigió su lectura de errores HTTP y la codificación UTF-8 para Windows PowerShell. Resultado final: 72/72.
3. La base habitual no tenía `usuarios.version_sesion`. Se aplicó `database/001_completar_esquema.sql` sin borrar datos. MySQL 8.0.46: diez tablas y diecinueve CHECK.
4. Faltaba `Jwt:Key` en User Secrets. Se generó una clave aleatoria de desarrollo fuera de Git y se comprobó el inicio habitual.
5. El selector de producto de la prueba web no incluía el stock que muestra la opción real. Se corrigió estáticamente; su resultado visual sigue pendiente.

## Límites y reproducción

No se probó visualmente ninguna pantalla en esta ejecución. No hay Chromium en la caché consultada ni Edge/Chrome en las rutas estándar comprobadas. Mantener las dos pruebas de `tests-web/flujos.spec.js`; cuando haya un navegador compatible instalado, establecer `E2E_BROWSER_PATH` y ejecutar `npm.cmd run test:e2e` con el servidor aislado activo. No ejecutar instalaciones de navegadores.

Las tres cuentas de la base habitual conservan hashes anteriores incompatibles con PBKDF2-SHA256. Se preservaron sus datos. Ejecutar `scripts/Crear-Administrador.ps1` de forma interactiva para una nueva cuenta; después crear o restablecer Almacen/Vendedor desde Usuarios. Hasta entonces, el login de esas cuentas antiguas no está habilitado. Las cuentas de las pruebas aisladas sí iniciaron sesión correctamente.

Los comandos exactos para repetir las suites están en [README](../README.md). No confundir el 8/8 verificado en API con una aprobación de todos los recorridos visuales.

Actualización posterior: login y permisos de la nueva cuenta Administrador comprobados también contra la base habitual (POST /api/auth/login, GET /api/auth/me y GET /api/usuarios). Servidor temporal detenido tras la comprobación. El bloqueo de inicialización de cuenta queda resuelto.

## Revisión final de entrega — 2026-11-30

- 42 pruebas .NET/MySQL aprobadas, sin fallos ni omisiones.
- 7 pruebas Playwright aprobadas, incluida recuperación tras fallo de recarga de usuarios.
- 72 comprobaciones HTTP aprobadas, ninguna fallida.
- Publicación Release generada en TestResults/entrega; no incluye json.json ni configuraciones *.local.json o *.backup-local.
- Página principal y OpenAPI locales respondieron HTTP 200.

Correcciones: contraseña nula al crear usuario devuelve validación 400; guardar usuario conserva la confirmación cuando falla recargar la lista; configuración privada excluida de publicación. Se cerraron dos instancias anteriores que bloqueaban recompilar.

Para ejecutar desde la raíz: dotnet run --project AbarrotesControl.Api --launch-profile http. Abrir http://localhost:5171. Si ya está iniciado, utilizar esa instancia. Para otro equipo, seguir README.md (MySQL, esquema SQL, conexión y clave JWT). La publicación Release necesita configuración externa de conexión y JWT. No se realizó despliegue ni push.

