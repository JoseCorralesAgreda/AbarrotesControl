# AbarrotesControl

Sistema de inventario para una tienda de abarrotes.
Permite llevar el control de productos, entradas de mercadería,
ventas y movimientos de stock desde una aplicación web.

## Enlaces del proyecto

- [Aplicación web en Azure](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/)
- [Swagger API REST](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/swagger/index.html)
- [Documentación OpenAPI](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/openapi/v1.json)

## Tecnologías utilizadas

- C#
- ASP.NET Core 10
- Entity Framework Core 9
- MySQL
- Dapper
- AutoMapper
- FluentValidation
- JWT
- HTML, CSS y JavaScript
- Microsoft Azure
- Railway

## Casos de uso

| Código | Caso de uso |
|---|---|
| CU-01 | Iniciar sesión |
| CU-02 | Registrar productos |
| CU-03 | Registrar entradas de mercadería |
| CU-04 | Registrar ventas |
| CU-05 | Consultar stock y alertas |
| CU-06 | Gestionar usuarios |
| CU-07 | Ajustar stock |
| CU-08 | Consultar historial de movimientos |

## Arquitectura del proyecto

Se trabajó con el enfoque Database First y una arquitectura
de cuatro capas.

- AbarrotesControl.Core: entidades, interfaces y DTOs.
- AbarrotesControl.Infrastructure: conexión a la base de datos,
  repositorios y mapeos.
- AbarrotesControl.Services: lógica de negocio y validaciones.
- AbarrotesControl.Api: controladores, autenticación y frontend.

El proyecto AbarrotesControl.Tests contiene las pruebas
automatizadas del sistema.

## Base de datos

Se utiliza MySQL con las siguientes tablas:

- usuarios
- categorias
- proveedores
- productos
- entradas_mercaderia
- detalle_entrada
- ventas
- detalle_venta
- ajustes_stock
- movimientos_stock

Los scripts SQL se encuentran dentro del repositorio.

## API REST

La API utiliza los cinco métodos HTTP:

| Método | Función |
|---|---|
| GET | Consultar registros |
| POST | Crear registros |
| PUT | Actualizar registros |
| PATCH | Actualizar campos específicos |
| DELETE | Desactivar registros según las reglas del negocio |

Los endpoints se encuentran documentados en Swagger.

## Roles del sistema

- Administrador: gestión de productos, usuarios e historial.
- Almacén: registro de entradas, ajustes de stock y alertas.
- Vendedor: registro de ventas y consulta de productos.

El acceso a los endpoints se controla mediante JWT y los
permisos correspondientes a cada rol.

## Ejecución local

### Requisitos

- .NET SDK 10
- MySQL Server
- Visual Studio o Visual Studio Code
- Git

### Clonar el repositorio

```bash
git clone https://github.com/JoseCorralesAgreda/AbarrotesControl.git
cd AbarrotesControl
```

Importar los scripts correspondientes en MySQL y configurar
la cadena de conexión ConnectionMySql y la clave Jwt:Key
mediante secretos de usuario o variables de entorno.

### Compilar el proyecto

```bash
dotnet restore
dotnet build
```

### Ejecutar la aplicación

```bash
dotnet run --project AbarrotesControl.Api
```

Abrir la dirección indicada en la terminal.

### Ejecutar las pruebas

```bash
dotnet test
```

Las pruebas de integración requieren una configuración
de MySQL disponible para el entorno de pruebas.

## Pruebas

El proyecto cuenta con pruebas unitarias, de integración
y pruebas del frontend mediante Playwright.

También se realizaron comprobaciones de los endpoints
mediante solicitudes HTTP y Postman.

Los archivos relacionados con las pruebas se encuentran
en el repositorio.

## Despliegue

La aplicación se encuentra publicada en Microsoft Azure
mediante App Service.

La base de datos MySQL está alojada en Railway y la conexión
se realiza mediante TLS.

La cadena de conexión y la clave JWT se configuran mediante
variables de entorno en Azure.

## Ramas

- main: rama principal del repositorio.
- proyecto-final: versión correspondiente a la entrega final.

## Integrantes

- José Franz Corrales Agreda
- Brian Salazar Mendoza

Universidad Católica Boliviana

Ingeniería de Sistemas - 2026
