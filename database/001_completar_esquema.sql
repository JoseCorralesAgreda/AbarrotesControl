-- Ejecutar después de abarrotes_control.sql sobre el esquema seleccionado.
-- No borra registros. Si un CHECK falla, corregir los datos mediante una revisión antes de reintentar.
SET @ddl = IF((SELECT COUNT(*) FROM information_schema.columns
 WHERE table_schema = DATABASE() AND table_name = 'usuarios' AND column_name = 'version_sesion') = 0,
 'ALTER TABLE usuarios ADD COLUMN version_sesion INT NOT NULL DEFAULT 0', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = 'usuarios' AND constraint_name = 'ck_usuarios_rol') = 0, 'ALTER TABLE usuarios ADD CONSTRAINT ck_usuarios_rol CHECK (rol IN (''Administrador'',''Almacen'',''Vendedor''))', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = 'productos' AND constraint_name = 'ck_productos_stock') = 0, 'ALTER TABLE productos ADD CONSTRAINT ck_productos_stock CHECK (stock_actual >= 0 AND stock_minimo >= 0)', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = 'productos' AND constraint_name = 'ck_productos_precio') = 0, 'ALTER TABLE productos ADD CONSTRAINT ck_productos_precio CHECK (precio_venta > 0)', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = 'detalle_entrada' AND constraint_name = 'ck_detalle_entrada_cantidad') = 0, 'ALTER TABLE detalle_entrada ADD CONSTRAINT ck_detalle_entrada_cantidad CHECK (cantidad > 0)', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = 'detalle_entrada' AND constraint_name = 'ck_detalle_entrada_costo') = 0, 'ALTER TABLE detalle_entrada ADD CONSTRAINT ck_detalle_entrada_costo CHECK (costo_unitario > 0)', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;

SET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = 'ajustes_stock' AND constraint_name = 'ck_ajustes_signo') = 0, 'ALTER TABLE ajustes_stock ADD CONSTRAINT ck_ajustes_signo CHECK (tipo = ''CORRECCION'' OR cantidad < 0)', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;
