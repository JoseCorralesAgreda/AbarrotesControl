# Guía de uso para la entrega

## Cómo se organiza el trabajo

Cada persona inicia sesión con su cuenta. El menú muestra las acciones de su rol:

| Rol | Trabajo |
|---|---|
| Administrador | Crear, editar y desactivar productos; gestionar usuarios; consultar entradas, ventas, movimientos y alertas. |
| Almacén | Recibir mercadería, consultar entradas y registrar ajustes de existencias. |
| Vendedor | Registrar ventas y consultar comprobantes, inventario y alertas. |

El administrador no registra ventas ni entradas con su propia cuenta. Debe crear las cuentas de Almacén y Vendedor desde **Usuarios**. La página de inventario explica estas responsabilidades y ofrece accesos a las acciones permitidas.

## Recorrido para demostrar el sistema

1. **Administrador → Nuevo producto.** Seleccionar categoría, indicar precio de venta y stock mínimo. El producto comienza con cero unidades.
2. **Almacén → Registrar entrada.** Elegir proveedor y fecha; añadir el producto, cantidad y costo unitario. La factura del proveedor es opcional. Guardar suma existencias y genera automáticamente un número de entrada.
3. **Almacén → Consultar entradas.** Buscar por proveedor, producto, documento o número y pulsar **Ver entrada**. No es necesario memorizar el número. La lista contiene las últimas 100 entradas; para una anterior, usar la consulta por número.
4. **Vendedor → Registrar venta.** Elegir producto y cantidad. Solo se ofrecen productos activos, con existencias y sin vencer. El precio se toma del producto; la cantidad máxima corresponde al stock disponible. Guardar descuenta existencias y muestra el comprobante.
5. **Stock y alertas.** Revisar productos sin stock, con stock bajo, próximos a vencer o vencidos. Un producto puede generar varias alertas.
6. **Almacén → Ajustes de inventario.** Para una rotura de dos unidades, elegir ROTURA y escribir −2. Para corregir una diferencia, usar CORRECCION con la cantidad positiva o negativa y explicar el motivo.
7. **Administrador → Historial de movimientos.** Filtrar por producto para comprobar la entrada, venta y ajuste, con responsable, cantidad, referencia y stock resultante.
8. **Historial de operaciones.** Abrir una entrada o venta para revisar fecha, productos, precios y total. Se muestran las últimas 100 entradas o 50 ventas; la consulta por número permite acceder a operaciones anteriores.

Ejemplo: entrada de 10 unidades, venta de 2 y rotura de 1 → stock final de **7**.

## Consultas, correcciones y cuentas

- Los importes se expresan en bolivianos (Bs).
- La cantidad de una entrada representa lo recibido en esa operación; su columna de stock muestra las existencias actuales al consultar.
- Las entradas, ventas y ajustes guardados no se editan ni borran. Las diferencias se corrigen mediante un ajuste justificado.
- Desactivar un producto conserva su historial. Para reactivarlo, editarlo y marcar **Activo**.
- Un producto vencido se muestra como **Vencido** y no se ofrece para vender. Se puede editar conservando su fecha original; no se permite asignarle otra fecha pasada.
- **Actualizar datos** recarga la pantalla actual. Si una operación se guardó pero falla la actualización de la lista, el mensaje distingue ambas situaciones para evitar registrarla otra vez.
- En **Usuarios**, elegir **Editar** carga la cuenta y muestra su nombre sobre el formulario. Para restablecer una contraseña, desplegar la sección correspondiente y seleccionar la cuenta por nombre y correo.
- Cerrar sesión limpia formularios y resultados. Los cambios de contraseña, rol o estado invalidan las sesiones afectadas.

Los catálogos de categorías y proveedores se inicializan mediante el SQL del proyecto. Esta versión no incorpora pantallas para administrarlos.

Para ejecutar el sistema y preparar las cuentas en otro equipo, consultar [README](../README.md).
