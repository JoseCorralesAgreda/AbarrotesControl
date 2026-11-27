CREATE DATABASE IF NOT EXISTS abarrotes_control CHARACTER SET utf8mb4;
USE abarrotes_control;

-- ---------- Tablas de la Evaluación 1 (CU-02, CU-03, CU-06) ----------
CREATE TABLE IF NOT EXISTS usuarios (
    id INT NOT NULL AUTO_INCREMENT,
    nombre VARCHAR(100) NOT NULL,
    email VARCHAR(255) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    version_sesion INT NOT NULL DEFAULT 0,
    rol VARCHAR(20) NOT NULL,
    activo TINYINT(1) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_usuarios_email (email),
    CONSTRAINT ck_usuarios_rol CHECK (rol IN ('Administrador','Almacen','Vendedor'))
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS categorias (
    id INT NOT NULL AUTO_INCREMENT,
    nombre VARCHAR(80) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_categorias_nombre (nombre)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS proveedores (
    id INT NOT NULL AUTO_INCREMENT,
    nombre VARCHAR(120) NOT NULL,
    telefono VARCHAR(20) NULL,
    activo TINYINT(1) NOT NULL,
    PRIMARY KEY (id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS productos (
    id INT NOT NULL AUTO_INCREMENT,
    nombre VARCHAR(120) NOT NULL,
    categoria_id INT NOT NULL,
    precio_venta DECIMAL(10,2) NOT NULL,
    stock_minimo INT NOT NULL,
    stock_actual INT NOT NULL,
    fecha_vencimiento DATE NULL,
    activo TINYINT(1) NOT NULL,
    creado_por INT NOT NULL,
    fecha_registro DATETIME NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_productos_nombre (nombre),
    KEY ix_productos_categoria_id (categoria_id),
    KEY ix_productos_creado_por (creado_por),
    CONSTRAINT ck_productos_stock CHECK (stock_actual >= 0 AND stock_minimo >= 0),
    CONSTRAINT ck_productos_precio CHECK (precio_venta > 0),
    CONSTRAINT fk_productos_categoria FOREIGN KEY (categoria_id)
        REFERENCES categorias (id) ON DELETE RESTRICT,
    CONSTRAINT fk_productos_usuario FOREIGN KEY (creado_por)
        REFERENCES usuarios (id) ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS entradas_mercaderia (
    id INT NOT NULL AUTO_INCREMENT,
    proveedor_id INT NOT NULL,
    usuario_id INT NOT NULL,
    fecha_entrada DATE NOT NULL,
    nro_documento VARCHAR(50) NULL,
    fecha_registro DATETIME NOT NULL,
    PRIMARY KEY (id),
    KEY ix_entradas_proveedor_id (proveedor_id),
    KEY ix_entradas_usuario_id (usuario_id),
    CONSTRAINT fk_entradas_proveedor FOREIGN KEY (proveedor_id)
        REFERENCES proveedores (id) ON DELETE RESTRICT,
    CONSTRAINT fk_entradas_usuario FOREIGN KEY (usuario_id)
        REFERENCES usuarios (id) ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS detalle_entrada (
    id INT NOT NULL AUTO_INCREMENT,
    entrada_id INT NOT NULL,
    producto_id INT NOT NULL,
    cantidad INT NOT NULL,
    costo_unitario DECIMAL(10,2) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_detalle_entrada_producto (entrada_id, producto_id),
    KEY ix_detalle_producto_id (producto_id),
    CONSTRAINT ck_detalle_entrada_cantidad CHECK (cantidad > 0),
    CONSTRAINT ck_detalle_entrada_costo CHECK (costo_unitario > 0),
    CONSTRAINT fk_detalle_entrada FOREIGN KEY (entrada_id)
        REFERENCES entradas_mercaderia (id) ON DELETE RESTRICT,
    CONSTRAINT fk_detalle_producto FOREIGN KEY (producto_id)
        REFERENCES productos (id) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ---------- Tablas nuevas: ventas (CU-04) ----------
CREATE TABLE IF NOT EXISTS ventas (
    id INT NOT NULL AUTO_INCREMENT,
    usuario_id INT NOT NULL,
    fecha_venta DATETIME NOT NULL,
    total DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (id),
    KEY ix_ventas_usuario_id (usuario_id),
    KEY ix_ventas_fecha_venta (fecha_venta),
    CONSTRAINT fk_ventas_usuario FOREIGN KEY (usuario_id)
        REFERENCES usuarios (id) ON DELETE RESTRICT,
    CONSTRAINT ck_ventas_total CHECK (total >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS detalle_venta (
    id INT NOT NULL AUTO_INCREMENT,
    venta_id INT NOT NULL,
    producto_id INT NOT NULL,
    cantidad INT NOT NULL,
    precio_unitario DECIMAL(10,2) NOT NULL,
    subtotal DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_detalle_venta_producto (venta_id, producto_id),
    KEY ix_detalle_venta_producto_id (producto_id),
    CONSTRAINT fk_detalle_venta FOREIGN KEY (venta_id)
        REFERENCES ventas (id) ON DELETE RESTRICT,
    CONSTRAINT fk_detalle_venta_producto FOREIGN KEY (producto_id)
        REFERENCES productos (id) ON DELETE RESTRICT,
    CONSTRAINT ck_detalle_venta_cantidad CHECK (cantidad > 0),
    CONSTRAINT ck_detalle_venta_precio CHECK (precio_unitario > 0)
) ENGINE=InnoDB;

-- ---------- Tabla nueva: ajustes de stock (CU-07) ----------
-- cantidad con signo: negativa = baja (pérdida, rotura, vencido); positiva = corrección al alza.
CREATE TABLE IF NOT EXISTS ajustes_stock (
    id INT NOT NULL AUTO_INCREMENT,
    producto_id INT NOT NULL,
    usuario_id INT NOT NULL,
    tipo VARCHAR(20) NOT NULL,
    cantidad INT NOT NULL,
    motivo VARCHAR(255) NOT NULL,
    fecha_ajuste DATETIME NOT NULL,
    PRIMARY KEY (id),
    KEY ix_ajustes_producto_id (producto_id),
    KEY ix_ajustes_usuario_id (usuario_id),
    CONSTRAINT fk_ajustes_producto FOREIGN KEY (producto_id)
        REFERENCES productos (id) ON DELETE RESTRICT,
    CONSTRAINT fk_ajustes_usuario FOREIGN KEY (usuario_id)
        REFERENCES usuarios (id) ON DELETE RESTRICT,
    CONSTRAINT ck_ajustes_tipo CHECK (tipo IN ('PERDIDA','ROTURA','VENCIMIENTO','CORRECCION')),
    CONSTRAINT ck_ajustes_cantidad CHECK (cantidad <> 0),
    CONSTRAINT ck_ajustes_signo CHECK (tipo = 'CORRECCION' OR cantidad < 0)
) ENGINE=InnoDB;

-- ---------- Tabla nueva: historial de movimientos (CU-08) ----------
-- Un registro por cada cambio de stock. cantidad con signo; referencia_id apunta
-- a la entrada, venta o ajuste que lo originó (según tipo).
CREATE TABLE IF NOT EXISTS movimientos_stock (
    id INT NOT NULL AUTO_INCREMENT,
    producto_id INT NOT NULL,
    usuario_id INT NOT NULL,
    tipo VARCHAR(20) NOT NULL,
    cantidad INT NOT NULL,
    stock_resultante INT NOT NULL,
    referencia_id INT NULL,
    fecha_movimiento DATETIME NOT NULL,
    PRIMARY KEY (id),
    KEY ix_movimientos_producto_fecha (producto_id, fecha_movimiento),
    KEY ix_movimientos_fecha (fecha_movimiento),
    KEY ix_movimientos_usuario_id (usuario_id),
    CONSTRAINT fk_movimientos_producto FOREIGN KEY (producto_id)
        REFERENCES productos (id) ON DELETE RESTRICT,
    CONSTRAINT fk_movimientos_usuario FOREIGN KEY (usuario_id)
        REFERENCES usuarios (id) ON DELETE RESTRICT,
    CONSTRAINT ck_movimientos_tipo CHECK (tipo IN ('ENTRADA','VENTA','AJUSTE')),
    CONSTRAINT ck_movimientos_cantidad CHECK (cantidad <> 0),
    CONSTRAINT ck_movimientos_stock CHECK (stock_resultante >= 0)
) ENGINE=InnoDB;


-- Catálogos iniciales; no contienen credenciales. Los usuarios se crean con --crear-admin.
INSERT INTO categorias (nombre) SELECT 'Abarrotes secos' FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM categorias WHERE nombre = 'Abarrotes secos');
INSERT INTO proveedores (nombre, telefono, activo) SELECT 'Distribuidora de prueba', NULL, 1 FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM proveedores WHERE nombre = 'Distribuidora de prueba');
