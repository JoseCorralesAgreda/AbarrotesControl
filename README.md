# AbarrotesControl — ejecución local

Inventario con ASP.NET Core 10, C#, Entity Framework Core 9, Dapper, MySQL, Repository, AutoMapper, FluentValidation, JWT y frontend HTML/CSS/JavaScript en `AbarrotesControl.Api/wwwroot`. Se mantiene Database First y la arquitectura de cuatro capas. Ver [criterios de evaluación y evidencia](docs/CRITERIOS_EVALUACION.md).

## Estado de la entrega (2026-11-30)

Rama `proyecto-final`. Los 8 casos de uso y los 5 métodos HTTP están implementados. La revisión de criterios incluye **41 pruebas .NET/MySQL aprobadas, sin fallos ni omisiones**, con Dapper operativo en el historial de movimientos. La comprobación anterior del 29/11 conserva como evidencia 75 solicitudes Postman / 158 aserciones y 72 comprobaciones HTTP aprobadas.

Frontend reorganizado con orientación por rol, listado y búsqueda de entradas, comprobantes completos, actualización de la pantalla activa y limpieza de datos al cerrar sesión. Se corrigieron la carga del formulario de usuarios y la edición de productos vencidos conservando su fecha. Ver [guía de uso para la entrega](docs/GUIA_USO_FINAL.md) y [resultados de pruebas](docs/RESULTADOS_PRUEBAS.md).

**6 pruebas Playwright aprobadas** con EdgeCore instalado, incluyendo el recorrido completo, los tres roles y todas sus pantallas en móvil. No se descargaron navegadores.

En este equipo ya existe una cuenta Administrador verificada; las credenciales se entregaron directamente al usuario. Las cuentas antiguas se conservaron y pueden restablecerse desde Usuarios. Para otro equipo, inicializar el acceso como se indica abajo.

## Instalar en otro equipo

Requisitos: SDK **.NET 10**, **MySQL 8.0.16 o superior** (verificado con 8.0.46) y cliente MySQL. PowerShell 5.1/7 para los scripts. Postman es opcional; Node.js solo para comprobaciones JavaScript y pruebas web existentes. No es necesario instalar navegadores para compilar ni probar la API.

```sh
git clone --branch proyecto-final https://github.com/JoseCorralesAgreda/AbarrotesControl.git
cd AbarrotesControl
dotnet restore AbarrotesControl.slnx
dotnet build AbarrotesControl.slnx
```

Desde un cliente MySQL abierto en la raíz del repositorio:

```sql
SOURCE abarrotes_control.sql;
USE abarrotes_control;
SOURCE database/001_completar_esquema.sql;
```

`abarrotes_control.sql` crea las diez tablas, restricciones y catálogos iniciales (categoría y proveedor). No crea usuarios con contraseñas públicas. Para una base existente, respaldarla y aplicar el script incremental sobre el esquema seleccionado; no borra registros. Si hay datos incompatibles con un CHECK, revisarlos antes de reintentar. No ejecutar migraciones de EF.

Configurar la conexión **real del equipo**, sin cambiar las credenciales de MySQL ni guardarlas en archivos versionados:

```sh
dotnet user-secrets set "ConnectionStrings:ConnectionMySql" "Server=localhost;Port=3306;Database=abarrotes_control;User=SU_USUARIO;Password=SU_CONTRASEÑA;" --project AbarrotesControl.Api
```

Generar una clave JWT local sin imprimirla (PowerShell):

```powershell
$bytes = New-Object byte[] 48
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
dotnet user-secrets set 'Jwt:Key' ([Convert]::ToBase64String($bytes)) --project AbarrotesControl.Api
```

Las variables `ConnectionStrings__ConnectionMySql` y `Jwt__Key` son alternativas a User Secrets. Emisor y audiencia están en `appsettings.json`; `Jwt:Minutos=60`, `Alertas:DiasVencimiento=15`. En este equipo se conservó la conexión existente y se generó la clave JWT en User Secrets.

## Inicializar el acceso y ejecutar

Crear una cuenta Administrador nueva; el script pide correo y contraseña oculta, llama al comando existente `--crear-admin`, guarda solamente el hash en MySQL y restaura las variables temporales:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Crear-Administrador.ps1
```

Usar un correo no registrado y una contraseña de 12–128 caracteres con mayúscula, minúscula, número y símbolo. No hay una contraseña predeterminada. El script no reemplaza usuarios antiguos ni elimina históricos. Tras iniciar sesión, crear Almacen y Vendedor desde **Usuarios**, o asignar nuevas contraseñas a las cuentas antiguas.

```sh
dotnet run --project AbarrotesControl.Api --launch-profile http
```

- Aplicación: **http://localhost:5171/**
- API: **http://localhost:5171/api** (usar un recurso, por ejemplo `/api/productos`)
- Swagger: **http://localhost:5171/swagger**
- OpenAPI: **http://localhost:5171/openapi/v1.json**

El frontend usa la API del mismo origen. Swagger permite login y autorización Bearer. Cerrar sesión revoca los tokens; cambios de rol, estado o contraseña también los invalidan.

## Pruebas locales

```sh
dotnet test AbarrotesControl.slnx
```

Sin `ABARROTES_TEST_MYSQL` las integraciones se omiten, lo que no significa aprobación. Para reutilizar la conexión de User Secrets y crear una base aislada `abarrotes_test_<GUID>`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Probar.ps1 -UsarConfiguracionLocal
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Servidor-Pruebas.ps1
```

El segundo comando deja una API de pruebas en `http://127.0.0.1:5189`. En otra terminal:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Postman-Pruebas.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verificar-Api.ps1 -BaseUrl http://127.0.0.1:5189 -UsarDatosPrueba
```

También se puede proporcionar `ABARROTES_TEST_MYSQL` y ejecutar `scripts/Probar.ps1` sin el modificador. La cuenta MySQL debe poder crear el esquema aislado y los triggers de prueba. Las bases se conservan; no se borran datos del usuario. En un entorno restringido de agentes puede ser necesario autorizar la ejecución fuera del aislamiento para TLS/DPAPI de Windows.

Importar `postman/AbarrotesControl.postman_collection.json` y `postman/Local.postman_environment.json`; configurar localmente baseUrl, correos de los tres roles y password (contraseña común solo de las cuentas de prueba). Ejecutar las ocho carpetas en orden. Captura JWT e identificadores automáticamente. El script CLI mantiene los resultados locales con `--no-report-events`.

`TestResults/` contiene evidencia y secretos temporales de pruebas, excluidos de Git; no compartir los reportes crudos. La suite web de `tests-web/flujos.spec.js` se ejecuta con `npm.cmd run test:e2e` después de iniciar el servidor aislado. Detecta Chrome, Edge y EdgeCore instalados en Windows; `E2E_BROWSER_PATH` permite indicar otro ejecutable compatible. No requiere descargar un navegador en este equipo. El servidor aislado debe iniciarse después de la suite .NET, porque esta genera una nueva base y credenciales temporales.

## Documentación

- [Estado persistente](docs/ESTADO_IMPLEMENTACION.md)
- [Informe final](docs/INFORME_FINAL_IMPLEMENTACION.md)
- [Resultados y límites de las pruebas](docs/RESULTADOS_PRUEBAS.md)
- [Endpoints](docs/ENDPOINTS_API.md)
- [Matriz de trazabilidad](docs/MATRIZ_TRAZABILIDAD.md)
- [Guía de defensa](docs/GUIA_DEFENSA.md)
- [Arquitectura, reglas y ejemplos](docs/GUIA.md)

Trabajo exclusivamente local. No se realizó push, merge, despliegue público ni descarga de navegadores.

## Si el puerto 5171 está ocupado

El mensaje `Failed to bind ... address already in use` indica que otra instancia está escuchando. Detener la ejecución anterior antes de iniciar otra: botón Detener en Visual Studio o Ctrl+C en la terminal que ejecuta `dotnet run`. Usar una sola forma de inicio a la vez. No cambiar el puerto ni detener todos los procesos dotnet para resolverlo.
- [Guía de uso para la entrega](docs/GUIA_USO_FINAL.md)
