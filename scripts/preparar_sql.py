from pathlib import Path
from zipfile import ZipFile
from xml.etree import ElementTree as ET
with ZipFile('C:/Users/JOSEFRANZ/Downloads/Abarrotes Control Actualizado.docx') as doc:
    root=ET.fromstring(doc.read('word/document.xml'))
ns={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
lines=[''.join(p.itertext()) for p in []]
lines=[''.join(t.text or '' for t in p.findall('.//w:t',ns)) for p in root.findall('.//w:p',ns)]
start=lines.index('CREATE DATABASE IF NOT EXISTS abarrotes_control CHARACTER SET utf8mb4;')
end=next(i for i in range(start,len(lines)) if lines[i].startswith('-- ---------- Datos semilla'))
sql='\n'.join(lines[start:end])+'\n'
sql=sql.replace('password_hash VARCHAR(255) NOT NULL,','password_hash VARCHAR(255) NOT NULL,\n    version_sesion INT NOT NULL DEFAULT 0,')
constraints={
'uq_usuarios_email (email)':'uq_usuarios_email (email),\n    CONSTRAINT ck_usuarios_rol CHECK (rol IN (\'Administrador\',\'Almacen\',\'Vendedor\'))',
'REFERENCES categorias (id) ON DELETE RESTRICT,':'REFERENCES categorias (id) ON DELETE RESTRICT,',
}
for a,b in constraints.items(): sql=sql.replace(a,b)
sql=sql.replace('CONSTRAINT fk_productos_categoria FOREIGN KEY', '''CONSTRAINT ck_productos_stock CHECK (stock_actual >= 0 AND stock_minimo >= 0),
    CONSTRAINT ck_productos_precio CHECK (precio_venta > 0),
    CONSTRAINT fk_productos_categoria FOREIGN KEY''')
sql=sql.replace('CONSTRAINT fk_detalle_entrada FOREIGN KEY', '''CONSTRAINT ck_detalle_entrada_cantidad CHECK (cantidad > 0),
    CONSTRAINT ck_detalle_entrada_costo CHECK (costo_unitario > 0),
    CONSTRAINT fk_detalle_entrada FOREIGN KEY''')
sql=sql.replace("CONSTRAINT ck_ajustes_cantidad CHECK (cantidad <> 0)","CONSTRAINT ck_ajustes_cantidad CHECK (cantidad <> 0),\n    CONSTRAINT ck_ajustes_signo CHECK (tipo = 'CORRECCION' OR cantidad < 0)")
sql+='''
-- Catálogos iniciales; no contienen credenciales. Los usuarios se crean con --crear-admin.
INSERT INTO categorias (nombre) SELECT 'Abarrotes secos' FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM categorias WHERE nombre = 'Abarrotes secos');
INSERT INTO proveedores (nombre, telefono, activo) SELECT 'Distribuidora de prueba', NULL, 1 FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM proveedores WHERE nombre = 'Distribuidora de prueba');
'''
Path('abarrotes_control.sql').write_text(sql,encoding='utf-8')
Path('database').mkdir(exist_ok=True)
incremental='''-- Ejecutar después de abarrotes_control.sql sobre el esquema seleccionado.
-- No borra registros. Si un CHECK falla, corregir los datos mediante una revisión antes de reintentar.
SET @ddl = IF((SELECT COUNT(*) FROM information_schema.columns
 WHERE table_schema = DATABASE() AND table_name = 'usuarios' AND column_name = 'version_sesion') = 0,
 'ALTER TABLE usuarios ADD COLUMN version_sesion INT NOT NULL DEFAULT 0', 'SELECT 1');
PREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;
'''
for table,name,expr in [
('usuarios','ck_usuarios_rol',"rol IN ('Administrador','Almacen','Vendedor')"),
('productos','ck_productos_stock','stock_actual >= 0 AND stock_minimo >= 0'),
('productos','ck_productos_precio','precio_venta > 0'),
('detalle_entrada','ck_detalle_entrada_cantidad','cantidad > 0'),
('detalle_entrada','ck_detalle_entrada_costo','costo_unitario > 0'),
('ajustes_stock','ck_ajustes_signo',"tipo = 'CORRECCION' OR cantidad < 0")]:
    ddl=f'ALTER TABLE {table} ADD CONSTRAINT {name} CHECK ({expr})'.replace("'","''")
    incremental+=f"\nSET @ddl = IF((SELECT COUNT(*) FROM information_schema.table_constraints WHERE constraint_schema = DATABASE() AND table_name = '{table}' AND constraint_name = '{name}') = 0, '{ddl}', 'SELECT 1');\nPREPARE stmt FROM @ddl; EXECUTE stmt; DEALLOCATE PREPARE stmt;\n"
Path('database/001_completar_esquema.sql').write_text(incremental,encoding='utf-8')
