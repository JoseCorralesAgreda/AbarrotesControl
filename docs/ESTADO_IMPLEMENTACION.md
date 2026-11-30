# Estado de implementación — AbarrotesControl

## Actualización final — 2026-11-30

Frontend revisado y corregido: guía por rol, listado/búsqueda de entradas, totales y fechas legibles, consulta de operaciones anteriores, actualización unificada, limpieza de sesión, estados de productos vencidos y carga segura del formulario de usuarios. Edición de productos vencidos corregida conservando su fecha original.

**Verificación de criterios: 41/41 pruebas .NET/MySQL y recorrido completo Playwright aprobado tras incorporar Dapper.** La revisión anterior aprobó las 6/6 pruebas de interfaz, con los tres roles y todas sus pantallas en móvil. Navegador EdgeCore existente; no se descargó ninguno. Los servidores iniciados por el agente están detenidos para permitir recompilar. Ver [matriz de criterios](CRITERIOS_EVALUACION.md). Azure y despliegue siguen pendientes por indicación del usuario.

Ver [resultados actuales](RESULTADOS_PRUEBAS.md) y [guía de uso](GUIA_USO_FINAL.md). Se conservaron los cambios locales que ya existían al comenzar esta revisión. Sin commit, push ni despliegue público.

## Registro anterior

El estado fechado el 29/11 se conserva como historial. Sus pendientes de pruebas visuales quedan sustituidos por los resultados actuales de arriba.

Actualizado: 2026-11-29. Rama exclusiva: **proyecto-final**. HEAD inicial `0a30bc8`; árbol inicial limpio. Sin commits, push, merge, cambios de rama ni despliegues.

## Lista de verificación persistente

- [x] Recuperar rama, git status, diferencias locales/preparadas e historial de diez commits.
- [x] Leer README, estado anterior, documentación existente y DOCX de Downloads.
- [x] Contrastar implementaciones y evitar rehacer las correcciones existentes.
- [x] Restauración y compilación: correctas, 0 errores/0 advertencias.
- [x] Ejecutar suite original: 36/36 aprobadas con MySQL real.
- [x] Ampliar pruebas para el flujo 0 → 20 → 15 → 13, matriz de roles y rollback de ajustes.
- [x] Suite ampliada: 39/39 aprobadas, 0 fallidas/omitidas (25 unitarias y 14 integraciones).
- [x] Cinco métodos HTTP comprobados en productos y usuarios; históricos preservados.
- [x] Postman real: 75 solicitudes, 158 aserciones, cero fallos.
- [x] Verificador HTTP corregido: 72/72 comprobaciones aprobadas.
- [x] MySQL habitual 8.0.46 conectado; diez tablas y diecinueve CHECK.
- [x] Aplicar script incremental existente a la base habitual: faltaba version_sesion; sin borrar datos.
- [x] Configurar clave JWT local en User Secrets; credenciales MySQL intactas.
- [x] Iniciar aplicación habitual en http://localhost:5171.
- [x] Frontend, Swagger y OpenAPI habituales: HTTP 200; login inexistente: 401 (consulta real a MySQL).
- [x] Conservar frontend y comprobar sintaxis JavaScript.
- [x] Conservar Playwright, corregir selector y permitir E2E_BROWSER_PATH.
- [x] Actualizar README, informe, resultados, matriz, endpoints y guía de defensa.
- [ ] Crear una NUEVA cuenta Administrador habitual con correo/contraseña definidos por el usuario.
- [ ] Recorridos visuales y dos pruebas Playwright con navegador ya instalado.

## Clasificación actual

| Caso | Implementación | Verificación actual |
|---|---|---|
| CU-01 Iniciar sesión | Implementado | API/MySQL aprobado; cuentas aisladas, JWT/roles/expiración/revocación |
| CU-02 Productos | Implementado | API/MySQL aprobado; cinco métodos y PATCH omitido/null |
| CU-03 Entradas | Implementado | API/MySQL aprobado; inventario, transacción y movimiento |
| CU-04 Ventas | Implementado | API/MySQL aprobado; precios, concurrencia, rollback y movimiento |
| CU-05 Stock/alertas | Implementado | API/MySQL aprobado; consultas y filtros |
| CU-06 Usuarios | Implementado | API/MySQL aprobado; cinco métodos, último admin y permisos |
| CU-07 Ajustes | Implementado | API/MySQL aprobado; signos, motivo, stock y rollback |
| CU-08 Movimientos | Implementado | API/MySQL aprobado; responsables, referencias, filtros/paginación e históricos |

GET, POST, PUT, PATCH y DELETE: **5/5 implementados y verificados**. Ocho CU verificados en backend; no afirmar aceptación visual completa.

## Bloqueos y decisiones

- Las tres cuentas antiguas de la base habitual tienen hashes incompatibles con el login seguro. Se conservaron. El usuario debe elegir una cuenta nueva mediante `scripts/Crear-Administrador.ps1`; luego podrá crear/restablecer Almacen y Vendedor desde Usuarios. Se solicitó el correo, sin pedir contraseñas por chat; todavía no hay respuesta.
- No se encontró Chromium en la caché consultada ni Edge/Chrome en rutas estándar. Dos pruebas visuales no ejecutadas. No descargar navegadores. Usar E2E_BROWSER_PATH cuando exista uno compatible.
- TLS de MySQL y DPAPI de Windows fallan dentro del sandbox; ejecución autorizada fuera del aislamiento aprobada. No se cambiaron contraseñas ni se deshabilitó TLS.
- Se conservan arquitectura, Database First, repositorios, frontend y datos. No se necesitan nuevas migraciones.
- Se mantiene la convención original: pérdidas/roturas/vencimientos se envían con cantidad negativa; correcciones aceptan ambos signos.

## Cambios y evidencia

Modificados: `AbarrotesControl.Tests/ApiIntegrationTests.cs`, `scripts/Probar.ps1`, `scripts/Verificar-Api.ps1`, `playwright.config.js`, `tests-web/flujos.spec.js`, `README.md`, `docs/GUIA.md`, este archivo, matriz, endpoints y guía de defensa. Nuevos: `scripts/Crear-Administrador.ps1`, informe final y resultados.

Evidencia local ignorada por Git: `TestResults/resultados.trx`, `TestResults/postman-resultados.json`; no publicar estos archivos porque los reportes pueden contener tokens. Bases aisladas conservadas. Detalles: [RESULTADOS_PRUEBAS.md](RESULTADOS_PRUEBAS.md), [INFORME_FINAL_IMPLEMENTACION.md](INFORME_FINAL_IMPLEMENTACION.md).

## Siguiente tarea exacta

Ejecutar en una terminal interactiva:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Crear-Administrador.ps1
```

Solicita correo nuevo y contraseña oculta. No se ejecutó interactivamente; sintaxis verificada. Luego iniciar sesión en http://localhost:5171 y verificar pantallas con los tres roles. El servidor habitual quedó iniciado; si no sigue activo, ejecutar:

```sh
dotnet run --project AbarrotesControl.Api --launch-profile http
```

Swagger: http://localhost:5171/swagger. Servidor aislado para Postman: http://127.0.0.1:5189 (scripts/Servidor-Pruebas.ps1). No repetir la auditoría ni las suites aprobadas salvo cambios nuevos o fallos.

## Corrección final: puerto ocupado

Se detectó una instancia anterior de `AbarrotesControl.Api.exe` (PID 11912) escuchando en 127.0.0.1:5171 y [::1]:5171. Se verificó su ruta dentro de este proyecto y se detuvo únicamente ese proceso. Comprobación posterior: puerto 5171 libre. La aplicación habitual ya no queda iniciada por el agente; iniciarla desde Visual Studio o desde la terminal, una sola vez. No fue necesario modificar código ni puertos.

## Acceso inicial resuelto

Se creó una nueva cuenta Administrador local conservando las tres cuentas anteriores. Login, JWT, perfil activo y acceso a GET /api/usuarios comprobados contra la base habitual mediante una instancia temporal en 127.0.0.1:5193, detenida al finalizar. La contraseña aleatoria se entregó al usuario y no se guardó en archivos del repositorio; MySQL conserva solamente su hash. Ya no está pendiente crear el primer administrador. Siguiente tarea: ingresar desde el frontend, crear/restablecer Almacen y Vendedor y completar la revisión visual. No quedó una instancia adicional ocupando el puerto 5171.
