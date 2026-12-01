# AbarrotesControl

Sistema web de inventario desarrollado para una tienda de
abarrotes. Su objetivo es facilitar el registro de productos,
entradas de mercadería, ventas y el control del stock.

## Enlaces del proyecto

- [Aplicación web en Azure](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/)
- [Swagger API REST](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/swagger/index.html)
- [Documentación OpenAPI](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/openapi/v1.json)

## Acceso al sistema

Para probar el sistema no es necesario instalar ningún programa.
Se puede ingresar directamente desde el enlace de Azure.

Las credenciales de prueba se proporcionarán al docente
de manera privada junto con la entrega del proyecto.

El sistema cuenta con tres roles:

| Rol | Funcionalidades |
|---|---|
| Administrador | Gestión de productos, usuarios e historial |
| Almacén | Entradas de mercadería, ajustes de stock y alertas |
| Vendedor | Registro de ventas y consulta de productos |

Cada usuario tiene acceso a las funcionalidades correspondientes
a su rol.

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

## Arquitectura

Se utilizó el enfoque Database First y una arquitectura
de cuatro capas para organizar el proyecto.

- **Core:** entidades, interfaces, DTOs y excepciones.
- **Infrastructure:** acceso a datos, repositorios y mapeos.
- **Services:** lógica de negocio y validaciones.
- **Api:** controladores, autenticación y frontend.

También se cuenta con el proyecto AbarrotesControl.Tests,
destinado a las pruebas automatizadas.

## Estructura del proyecto

```text
AbarrotesControl/
├── AbarrotesControl.Api/
├── AbarrotesControl.Core/
├── AbarrotesControl.Infrastructure/
├── AbarrotesControl.Services/
├── AbarrotesControl.Tests/
├── database/
├── docs/
├── postman/
├── scripts/
├── tests-web/
└── README.md
```

## Base de datos

El sistema utiliza MySQL y está compuesto por diez tablas:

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

La API utiliza los siguientes métodos HTTP:

| Método | Descripción |
|---|---|
| GET | Consultar información |
| POST | Registrar información |
| PUT | Actualizar un registro |
| PATCH | Actualizar campos específicos |
| DELETE | Desactivar registros según las reglas de negocio |

Los endpoints y sus parámetros se encuentran documentados
en Swagger.

La autenticación se realiza mediante JWT. Para acceder
a los endpoints protegidos se debe obtener un token
mediante el endpoint POST /api/auth/login.

## Ejecución local

### Requisitos

- .NET SDK 10
- MySQL Server
- MySQL Workbench
- Visual Studio o Visual Studio Code
- Git

### Clonar el repositorio

```bash
git clone https://github.com/JoseCorralesAgreda/AbarrotesControl.git
cd AbarrotesControl
```

### Configurar la base de datos

Importar los scripts SQL correspondientes en MySQL.

Configurar la cadena de conexión ConnectionMySql y la
clave Jwt:Key mediante secretos de usuario o variables
de entorno.

Las credenciales privadas no se incluyen en el repositorio.

### Compilar

```bash
dotnet restore
dotnet build
```

### Ejecutar

```bash
dotnet run --project AbarrotesControl.Api
```

Abrir la dirección que aparece en la terminal.

## Pruebas

El proyecto cuenta con pruebas unitarias, de integración
y pruebas del frontend mediante Playwright.

Para ejecutar las pruebas de .NET:

```bash
dotnet test
```

Las pruebas de integración requieren una instancia MySQL
configurada para pruebas.

También se realizaron pruebas de los endpoints mediante
Postman y solicitudes HTTP.

Los archivos y evidencias se encuentran en las carpetas
docs, postman y tests-web.

## Despliegue

La aplicación fue desplegada en Microsoft Azure utilizando
App Service con .NET 10.

La base de datos se encuentra alojada en Railway. Se
migraron las diez tablas del sistema junto con sus datos.

| Componente | Servicio |
|---|---|
| Frontend | Azure App Service |
| Backend | Azure App Service |
| Base de datos | MySQL - Railway |
| Seguridad | JWT |
| Conexión a la base de datos | TLS |

La cadena de conexión y la clave JWT se administran
mediante variables de entorno en Azure.

Se verificó el acceso público a la aplicación, el inicio
de sesión, la consulta del inventario y el acceso a Swagger.

## Ramas del repositorio

- main: rama principal del proyecto.
- proyecto-final: versión correspondiente a la entrega final.

## Integrantes

- José Franz Corrales Agreda
- Brian Salazar Mendoza

Universidad Católica Boliviana

Ingeniería de Sistemas

Gestión 2026
