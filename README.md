# AbarrotesControl

Sistema de inventario para tiendas de abarrotes con ASP.NET Core 10, EF Core 9, MySQL, AutoMapper, FluentValidation y frontend HTML/CSS/JavaScript.

Implementa CU-01 autenticación JWT, CU-02 productos, CU-03 entradas, CU-04 ventas, CU-05 stock y alertas, CU-06 usuarios, CU-07 ajustes y CU-08 historial. Incluye GET, POST, PUT, PATCH y DELETE reales; conserva la arquitectura de cuatro capas y Database First.

## Documentación

- [Instalación, arquitectura, configuración, roles, ejemplos HTTP, DER, pruebas y demostración](docs/GUIA.md).
- [Tabla completa de endpoints y ubicación de los métodos HTTP](docs/ENDPOINTS.md).
- [Reglas de negocio y matriz de trazabilidad](docs/TRAZABILIDAD.md).
- [Informe final y resultados de verificación](docs/INFORME_FINAL.md).
- [Colección Postman](postman/AbarrotesControl.postman_collection.json) y [entorno sin secretos](postman/Local.postman_environment.json).

## Inicio

Requiere .NET 10 y MySQL 8.0.16 o superior. Aplicar `abarrotes_control.sql` y `database/001_completar_esquema.sql`, configurar la conexión y `Jwt:Key` mediante User Secrets o variables de entorno, y crear un administrador con el comando local `--crear-admin`. Los pasos completos están en la guía.

```sh
dotnet restore
dotnet build
dotnet test
dotnet run --project AbarrotesControl.Api --launch-profile http
```

Aplicación: http://localhost:5171/ · Swagger: http://localhost:5171/swagger

Las pruebas MySQL necesitan `ABARROTES_TEST_MYSQL` y crean una base aislada `abarrotes_test_<GUID>`; sin esa variable se marcan omitidas. No hay credenciales de acceso públicas ni hashes ficticios en los scripts nuevos.

## Integridad y seguridad

Los precios y totales se calculan en el servidor. Entradas, ventas y ajustes actualizan stock y movimientos dentro de una transacción. Productos y usuarios se desactivan lógicamente; los históricos son inmutables. PATCH distingue campos omitidos de null y nunca permite cambiar stock directamente. Los permisos se exigen desde el backend.

No se realizó push, merge a master ni despliegue público. Consultar el informe para las verificaciones ejecutadas y limitaciones de la instalación existente.
