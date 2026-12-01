# AbarrotesControl

Sistema web de inventario para una tienda de abarrotes, desarrollado como proyecto universitario. Permite administrar productos, registrar entradas de mercadería y ventas, controlar el stock y gestionar usuarios según su rol.

## Enlaces del proyecto

- [Aplicación web en Azure](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/)
- [Documentación de la API - Swagger](https://abarrotescontrol-api-dtahawe8gxbbbcdj.westus3-01.azurewebsites.net/swagger/index.html)

## Tecnologías utilizadas

- C# y ASP.NET Core 10
- MySQL
- Entity Framework Core y Dapper
- AutoMapper y FluentValidation
- JWT
- HTML, CSS y JavaScript
- Microsoft Azure y Railway

## Funcionalidades

- CU-01: Iniciar sesión.
- CU-02: Registrar productos.
- CU-03: Registrar entradas de mercadería.
- CU-04: Registrar ventas.
- CU-05: Consultar stock y alertas.
- CU-06: Gestionar usuarios.
- CU-07: Ajustar stock.
- CU-08: Consultar historial de movimientos.

La API utiliza los métodos HTTP GET, POST, PUT, PATCH y DELETE.

## Arquitectura

El proyecto utiliza el enfoque Database First y está dividido en cuatro capas:

| Capa | Responsabilidad |
|---|---|
| Core | Entidades, DTOs e interfaces. |
| Infrastructure | Acceso a datos y repositorios. |
| Services | Lógica de negocio y validaciones. |
| Api | Controladores, autenticación y presentación. |

También cuenta con un proyecto independiente para las pruebas automatizadas.

## Despliegue

La aplicación está desplegada en Microsoft Azure mediante App Service. La base de datos MySQL se encuentra alojada en Railway y contiene las diez tablas del sistema.

## Ramas del repositorio

- `main`: rama principal del proyecto.
- `proyecto-final`: versión correspondiente a la entrega final.

## Integrantes

- José Franz Corrales Agreda
- Brian Salazar Mendoza

Universidad Católica Boliviana  
Carrera de Ingeniería de Sistemas  
Gestión 2026

