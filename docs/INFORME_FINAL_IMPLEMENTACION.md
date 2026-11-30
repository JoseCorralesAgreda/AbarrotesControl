# Informe final de implementación local — AbarrotesControl

Fecha: 2026-11-29. Rama exclusiva: **proyecto-final**, partiendo de `0a30bc8`. Árbol inicial limpio. Se preservó la implementación anterior; no se modificaron otras ramas, no se hicieron commits, push ni merge, y no se desplegó nada ni se descargaron navegadores.

## Revisión de entrega — 2026-11-30

La interfaz fue corregida y verificada con los tres roles. Ahora ofrece consulta de entradas mediante listado y búsqueda, orientación sobre el flujo de trabajo, historial con totales y acceso por número a operaciones anteriores, filtros de estado y una presentación adaptable a móvil. Se resolvieron cargas duplicadas, datos que sobrevivían al cierre de sesión y la carrera al editar usuarios. El backend permite editar productos vencidos conservando su fecha original.

**Resultado final: 40 pruebas .NET/MySQL y 6 pruebas de navegador aprobadas, sin fallos ni omisiones.** Se comprobó el recorrido de inventario 0 → 10 → 8 → 7 y todas las pantallas por rol en móvil. Se utilizó EdgeCore ya instalado y bases de pruebas aisladas.

La aplicación habitual está iniciada en http://localhost:5171. La [guía para la entrega](GUIA_USO_FINAL.md) explica cómo demostrar cada operación. Los [resultados actuales](RESULTADOS_PRUEBAS.md) detallan la evidencia y el alcance.

## Informe histórico del 2026-11-29: resultado y límites

Los pendientes visuales mencionados a continuación quedan resueltos por la revisión del 30/11. La cuenta Administrador habitual ya había sido creada y verificada antes de esta revisión, como consta en las actualizaciones del proyecto.

| Criterio | Estado |
|---|---|
| Casos de uso implementados | **8/8** |
| Casos de uso verificados | **8/8 en API/MySQL**; recorridos visuales pendientes |
| Métodos HTTP implementados | **5/5** |
| Métodos HTTP verificados | **5/5**, productos y usuarios |
| Compilación | Correcta, 0 errores y 0 advertencias |
| MySQL | 8.0.46 local conectado; diez tablas; esquema habitual actualizado sin borrar datos |
| Backend habitual | Iniciado en `http://localhost:5171` con conexión existente y JWT en User Secrets |
| Backend de pruebas | Iniciado en `http://127.0.0.1:5189`, base aislada |
| Frontend | Servido HTTP 200; sintaxis JS correcta; interacción visual pendiente |
| JWT y autorización | Verificados con usuarios aislados: roles, 401/403, expiración y revocación |
| Acceso habitual | Pendiente crear una nueva cuenta válida; tres cuentas antiguas con hash incompatible conservadas |
| Swagger | UI y OpenAPI HTTP 200, JWT y cinco métodos documentados |
| Postman | Colección existente ejecutada: 75 solicitudes y 158 aserciones aprobadas |
| Pruebas .NET | 39 aprobadas, 0 fallidas, 0 omitidas |
| Verificador HTTP | 72 aprobadas, 0 fallidas |
| Pruebas bloqueadas | Dos pruebas Playwright sin ejecutar por navegador no disponible |
| Errores críticos de código detectados pendientes | Ninguno en el alcance API probado; no equivale a garantía de ausencia de defectos |

**La aceptación integral del frontend y el acceso habitual todavía no se declaran terminados.** Se necesita definir la nueva cuenta administrativa y ejecutar los recorridos visuales con un navegador ya instalado.

## Recuperación y trabajo realizado

Se contrastaron el DOCX de Downloads, README, estado anterior, código y SQL. Las correcciones de IDs, ejemplos PATCH y formulario de usuarios ya existían. Se conservaron; el informe anterior tenía pendientes obsoletos.

Se añadieron tres integraciones: flujo exacto 0 → 20 → 15 → 13 con conservación histórica, matriz de permisos y cambio de rol, y rollback de ajustes ante fallo del movimiento. La suite existente comprueba además concurrencia de ventas y rollback de entradas/ventas.

Se corrigió `Probar.ps1` para que la configuración local no dependa de un respaldo privado inexistente en otros equipos. `Verificar-Api.ps1` ahora autentica por rol, admite Windows PowerShell 5.1/7 y valida los errores sin depender de parámetros exclusivos de PowerShell 7. Se corrigió la codificación para ese entorno. Se conservó Playwright, corrigiendo un selector de venta y habilitando la ruta de un navegador ya instalado mediante `E2E_BROWSER_PATH`.

Se agregó un inicializador administrativo interactivo que reutiliza `--crear-admin`, solicita contraseña oculta y no la escribe en archivos. Su sintaxis fue verificada; su ejecución interactiva en la base habitual requiere que el usuario defina su nueva cuenta.

En la configuración local, faltaba la clave JWT; se generó y guardó en User Secrets con autorización. La base habitual carecía de `usuarios.version_sesion`: se aplicó el script incremental existente, preservando datos y credenciales MySQL. Se comprobó el arranque y una consulta real de login (401 para correo inexistente). Se detectaron tres hashes antiguos incompatibles; no se reemplazaron ni se inventaron contraseñas del usuario.

## CU y métodos

CU-01 autenticación, CU-02 productos, CU-03 entradas, CU-04 ventas, CU-05 stock/alertas, CU-06 usuarios, CU-07 ajustes y CU-08 movimientos: implementados y verificados en API/MySQL. GET, POST, PUT, PATCH y DELETE se verificaron en ambos módulos editables, incluyendo persistencia, PATCH omitido/null y bajas lógicas. Históricos sin rutas PUT/PATCH/DELETE. Ver [matriz](MATRIZ_TRAZABILIDAD.md) y [endpoints](ENDPOINTS_API.md).

El flujo obligatorio comprobó movimientos **ENTRADA +20, VENTA -5, AJUSTE -2**, stock resultante **20, 15, 13**, usuario autenticado, referencias y conservación de entrada/venta/ajuste/movimientos después de desactivar el producto. La venta tomó el precio vigente de la base.

## Archivos modificados

- `AbarrotesControl.Tests/ApiIntegrationTests.cs`: tres pruebas de integración adicionales.
- `scripts/Probar.ps1`: resolución de conexión local sin respaldo obligatorio.
- `scripts/Verificar-Api.ps1`: JWT por rol, localhost, compatibilidad PowerShell y comprobaciones reales.
- `scripts/Crear-Administrador.ps1` (nuevo): inicialización interactiva segura.
- `playwright.config.js`: ejecutable de navegador existente configurable.
- `tests-web/flujos.spec.js`: selector ajustado al texto real de producto/stock.
- `README.md`, `docs/GUIA.md`: instalación y ejecución local, enlaces corregidos y sin instrucciones de instalar navegadores.
- `docs/ESTADO_IMPLEMENTACION.md`: estado persistente actualizado.
- `docs/INFORME_FINAL_IMPLEMENTACION.md` y `docs/RESULTADOS_PRUEBAS.md` (nuevos): resultados actuales y límites.
- `docs/MATRIZ_TRAZABILIDAD.md`, `docs/ENDPOINTS_API.md`, `docs/GUIA_DEFENSA.md`: trazabilidad, evidencia y rutas exactas.

Fuera de Git: clave JWT en User Secrets, actualización incremental de esquema MySQL, bases y archivos locales de prueba. No se imprimieron ni versionaron secretos. Los datos de prueba quedaron en esquemas separados y se conservaron.

## Inicio y pendientes exactos

En la raíz, crear una cuenta nueva sin enviar la contraseña por chat:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Crear-Administrador.ps1
```

Luego:

```sh
dotnet run --project AbarrotesControl.Api --launch-profile http
```

Aplicación **http://localhost:5171/**. API **http://localhost:5171/api**. Swagger **http://localhost:5171/swagger**. Si el servidor que se dejó iniciado sigue activo, usarlo sin iniciar una segunda instancia en el mismo puerto.

Siguiente tarea exacta: definir la nueva cuenta Administrador con el script interactivo; iniciar sesión, crear/restablecer Almacen y Vendedor, y verificar formularios, navegación, avisos, roles y sesión expirada en un navegador existente. Para Playwright, usar `E2E_BROWSER_PATH` y el servidor aislado; no instalar Chromium.

La configuración TLS/DPAPI funciona desde una terminal normal. Los primeros intentos bajo el sandbox fallaron; las repeticiones autorizadas fuera del aislamiento pasaron. Todos los resultados finales y comandos reproducibles están en [RESULTADOS_PRUEBAS.md](RESULTADOS_PRUEBAS.md) y [README](../README.md).

## Actualización posterior: cuenta inicial habilitada

Resuelto el bloqueo del acceso habitual: se creó un administrador local nuevo, conservando los usuarios antiguos. Se verificaron login, JWT, cuenta activa y consulta administrativa de usuarios sobre la base habitual. La instancia temporal de verificación se detuvo al finalizar; no se dejó ocupado el puerto habitual. Credenciales entregadas directamente al usuario, sin incorporarlas a Git. Permanece pendiente la revisión visual del frontend.
