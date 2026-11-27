"""Genera la colección de demostración sin credenciales; requiere usuarios por rol."""
import json
from pathlib import Path
folders=[]
def folder(name):
    f={'name':name,'item':[]}; folders.append(f); return f['item']
def request(items,name,method,path,body=None,code=200,capture=None,extra=None,noauth=False):
    req={'method':method,'header':[{'key':'Accept','value':'application/json'}], 'url':'{{baseUrl}}/api/'+path}
    if noauth: req['auth']={'type':'noauth'}
    if body is not None:
        raw=json.dumps(body,ensure_ascii=False)
        for key in ['productoId','categoriaId','proveedorId','usuarioId']:
            raw=raw.replace('"{{'+key+'}}"','{{'+key+'}}')
        req['header'].append({'key':'Content-Type','value':'application/json'})
        req['body']={'mode':'raw','raw':raw,'options':{'raw':{'language':'json'}}}
    script=[f'pm.test("HTTP {code}", () => pm.response.to.have.status({code}));']
    if code!=204: script.append('pm.test("Respuesta estandarizada", () => pm.expect(pm.response.json()).to.have.property("'+('data' if code<300 else 'message')+'"));')
    if capture: script.append(f'if (pm.response.code === {code}) pm.collectionVariables.set("{capture}", pm.response.json().data.id);')
    script+=extra or []
    items.append({'name':name,'request':req,'event':[{'listen':'test','script':{'type':'text/javascript','exec':script}}]})
def login(items,role):
    request(items,'Iniciar sesión '+role,'POST','auth/login',{'email':'{{'+role+'Email}}','password':'{{password}}'},extra=[
        'if (pm.response.code === 200) pm.collectionVariables.set("token", pm.response.json().data.token);',
        'pm.test("No expone hash", () => pm.expect(pm.response.text()).not.to.include("passwordHash"));'],noauth=True)
f=folder('CU-01 - Autenticación')
request(f,'Acceso sin token','GET','productos',code=401,noauth=True)
request(f,'Credenciales incorrectas','POST','auth/login',{'email':'{{adminEmail}}','password':'incorrecta'},401,noauth=True)
login(f,'admin'); request(f,'Mi sesión','GET','auth/me')
f=folder('CU-02 - Productos')
request(f,'Categorías','GET','categorias',extra=['pm.collectionVariables.set("categoriaId", pm.response.json().data[0].id);'])
product={'nombre':'Postman {{$guid}}','categoriaId':'{{categoriaId}}','precioVenta':12.5,'stockMinimo':3,'fechaVencimiento':None}
request(f,'Crear producto con stock cero','POST','productos',product,201,'productoId',['pm.test("Stock inicial cero", () => pm.expect(pm.response.json().data.stockActual).to.eql(0));'])
request(f,'Listar productos','GET','productos'); request(f,'Consultar producto','GET','productos/{{productoId}}')
request(f,'PUT completo','PUT','productos/{{productoId}}',{**product,'activo':True})
request(f,'PATCH solo precio','PATCH','productos/{{productoId}}',{'precioVenta':15})
request(f,'PATCH limpiar vencimiento','PATCH','productos/{{productoId}}',{'fechaVencimiento':None})
request(f,'PUT incompleto rechazado','PUT','productos/{{productoId}}',{'nombre':'Incompleto'},400)
request(f,'Stock directo rechazado','PATCH','productos/{{productoId}}',{'stockActual':99},400)
request(f,'Nombre null rechazado','PATCH','productos/{{productoId}}',{'nombre':None},400)
request(f,'Precio inválido','POST','productos',{**product,'precioVenta':0},400)
request(f,'ID inválido en productos','GET','productos/0',code=400)
request(f,'Producto inexistente','GET','productos/2147483647',code=404)
request(f,'Producto desechable','POST','productos',product,201,'desechableId')
request(f,'DELETE lógico','DELETE','productos/{{desechableId}}',code=204)
request(f,'Conserva registro inactivo','GET','productos/{{desechableId}}',extra=['pm.test("Eliminación lógica", () => pm.expect(pm.response.json().data.activo).to.eql(false));'])
f=folder('CU-03 - Entradas de mercadería'); login(f,'almacen')
request(f,'Proveedores','GET','proveedores',extra=['pm.collectionVariables.set("proveedorId", pm.response.json().data[0].id);'])
entry={'proveedorId':'{{proveedorId}}','fechaEntrada':'{{hoy}}','detalles':[{'productoId':'{{productoId}}','cantidad':10,'costoUnitario':5}]}
request(f,'Entrada con movimiento','POST','entradas',entry,201,'entradaId')
request(f,'Listar entradas','GET','entradas'); request(f,'Detalle entrada','GET','entradas/{{entradaId}}')
request(f,'Entrada vacía','POST','entradas',{**entry,'detalles':[]},400)
request(f,'Productos duplicados','POST','entradas',{**entry,'detalles':entry['detalles']*2},400)
request(f,'Entrada inmutable (DELETE rechazado)','DELETE','entradas/{{entradaId}}',code=405)
request(f,'Almacén no administra usuarios','GET','usuarios',code=403)
f=folder('CU-04 - Ventas'); login(f,'vendedor')
sale={'detalles':[{'productoId':'{{productoId}}','cantidad':2}]}
request(f,'Registrar venta a precio vigente','POST','ventas',sale,201,'ventaId',['pm.test("Total calculado", () => pm.expect(pm.response.json().data.total).to.eql(30));'])
request(f,'Listar ventas','GET','ventas'); request(f,'Detalle venta','GET','ventas/{{ventaId}}')
request(f,'Stock insuficiente','POST','ventas',{'detalles':[{'productoId':'{{productoId}}','cantidad':9999}]},409)
request(f,'Cantidad inválida','POST','ventas',{'detalles':[{'productoId':'{{productoId}}','cantidad':0}]},400)
request(f,'Duplicados','POST','ventas',{'detalles':sale['detalles']*2},400)
request(f,'Precio enviado por cliente rechazado','POST','ventas',{'detalles':[{'productoId':'{{productoId}}','cantidad':1,'precioUnitario':0.01}]},400)
request(f,'Venta inmutable (PUT rechazado)','PUT','ventas/{{ventaId}}',{},405)
request(f,'Vendedor no crea productos','POST','productos',product,403)
f=folder('CU-05 - Stock y alertas')
request(f,'Stock actual','GET','stock'); request(f,'Stock individual','GET','stock/{{productoId}}')
request(f,'Buscar y filtrar categoría','GET','stock?buscar=Postman&categoriaId={{categoriaId}}')
request(f,'Resumen de alertas','GET','alertas')
for tipo in ['SIN_STOCK','STOCK_BAJO','POR_VENCER','VENCIDO']: request(f,'Alertas '+tipo,'GET','alertas?tipo='+tipo)
request(f,'Alerta inválida','GET','alertas?tipo=OTRA',code=400)
f=folder('CU-06 - Usuarios'); login(f,'admin')
user={'nombre':'Demostración','email':'{{$guid}}@test.local','rol':'Vendedor','password':'{{password}}'}
request(f,'Crear usuario','POST','usuarios',user,201,'usuarioId')
request(f,'Usuarios','GET','usuarios'); request(f,'Usuario por ID','GET','usuarios/{{usuarioId}}')
request(f,'PUT usuario completo','PUT','usuarios/{{usuarioId}}',{'nombre':'Editado','email':'{{$guid}}@test.local','rol':'Almacen','activo':True})
request(f,'PATCH rol','PATCH','usuarios/{{usuarioId}}',{'rol':'Vendedor'})
request(f,'Desactivar usuario','DELETE','usuarios/{{usuarioId}}',code=204)
request(f,'Reactivar usuario','PATCH','usuarios/{{usuarioId}}',{'activo':True})
request(f,'Rol inválido','PATCH','usuarios/{{usuarioId}}',{'rol':'Dueño'},400)
request(f,'Contraseña débil','PATCH','usuarios/{{usuarioId}}',{'password':'123'},400)
request(f,'ID inválido en usuarios','GET','usuarios/0',code=400)
f=folder('CU-07 - Ajustes de stock'); login(f,'almacen')
adjustment={'productoId':'{{productoId}}','tipo':'ROTURA','cantidad':-1,'motivo':'Envase roto en demostración'}
request(f,'Registrar ajuste','POST','ajustes',adjustment,201,'ajusteId',['pm.test("Stock resultante", () => pm.expect(pm.response.json().data.stockResultante).to.eql(7));'])
request(f,'Historial ajustes','GET','ajustes'); request(f,'Detalle ajuste','GET','ajustes/{{ajusteId}}')
request(f,'Cantidad cero','POST','ajustes',{**adjustment,'cantidad':0},400)
request(f,'Sin motivo','POST','ajustes',{**adjustment,'motivo':''},400)
request(f,'Evita stock negativo','POST','ajustes',{**adjustment,'cantidad':-999},409)
request(f,'Ajuste inmutable (PATCH rechazado)','PATCH','ajustes/{{ajusteId}}',{},405)
f=folder('CU-08 - Historial de movimientos'); login(f,'admin')
request(f,'Historial paginado','GET','movimientos?productoId={{productoId}}&ascendente=true&pagina=1&tamano=25',extra=[
    'pm.test("Tres movimientos", () => pm.expect(pm.response.json().data.total).to.eql(3));',
    'pm.collectionVariables.set("movimientoId", pm.response.json().data.items[0].id);'])
request(f,'Detalle movimiento','GET','movimientos/{{movimientoId}}')
request(f,'Filtrar por tipo','GET','movimientos?tipo=VENTA&productoId={{productoId}}')
request(f,'Página inválida','GET','movimientos?pagina=0',code=400)
request(f,'No permite borrar historial','DELETE','movimientos/{{movimientoId}}',code=405)
request(f,'Cerrar sesión','POST','auth/logout',{},204)
request(f,'Token revocado','GET','productos',code=401)
collection={'info':{'name':'AbarrotesControl - CU01 a CU08','schema':'https://schema.getpostman.com/json/collection/v2.1.0/collection.json','description':'Ejecutar en base de pruebas. Crear cuentas por rol, configurar entorno y ejecutar las ocho carpetas en orden. No usar sobre producción.'},
 'auth':{'type':'bearer','bearer':[{'key':'token','value':'{{token}}','type':'string'}]},
 'variable':[{'key':k,'value':''} for k in ['token','productoId','categoriaId','proveedorId','usuarioId','entradaId','ventaId','ajusteId','movimientoId','desechableId']],
 'event':[{'listen':'prerequest','script':{'type':'text/javascript','exec':['const d = new Date(); pm.variables.set("hoy", [d.getFullYear(), String(d.getMonth()+1).padStart(2,"0"), String(d.getDate()).padStart(2,"0")].join("-"));']}}], 'item':folders}
out=Path('postman'); out.mkdir(exist_ok=True)
(out/'AbarrotesControl.postman_collection.json').write_text(json.dumps(collection,ensure_ascii=False,indent=2),encoding='utf-8')
env={'name':'AbarrotesControl - Local','values':[{'key':k,'value':v,'enabled':True,'type':'secret' if k=='password' else 'default'} for k,v in {'baseUrl':'http://localhost:5171','adminEmail':'','almacenEmail':'','vendedorEmail':'','password':''}.items()], '_postman_variable_scope':'environment'}
(out/'Local.postman_environment.json').write_text(json.dumps(env,ensure_ascii=False,indent=2),encoding='utf-8')
