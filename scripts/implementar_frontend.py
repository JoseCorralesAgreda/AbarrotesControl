from pathlib import Path
root=Path('AbarrotesControl.Api/wwwroot')
p=root/'app.js'; js=p.read_text(encoding='utf-8')
js=js.replace('    if (!titles[name]) return;', '    if (!titles[name] || !canView(name)) return;')
js=js.replace('async function api(path, body) {','async function api(path, body, method) {')
js=js.replace('method: body === undefined ? "GET" : "POST",','method: method || (body === undefined ? "GET" : "POST"),')
js=js.replace('headers: body === undefined ? { Accept: "application/json" } : { Accept: "application/json", "Content-Type": "application/json" },','headers: { Accept: "application/json", "Content-Type": "application/json", ...(sessionStorage.getItem("token") ? { Authorization: "Bearer " + sessionStorage.getItem("token") } : {}) },')
js=js.replace('    if (!response.ok) {','    if (response.status === 401 && path !== "auth/login") expireSession();\n    if (!response.ok) {')
js=js.replace('api("proveedores")','(sessionUser?.rol === "Vendedor" ? Promise.resolve([]) : api("proveedores"))')
js=js.replace("'</span></td></tr>'", "'</span>' + productActions(p) + '</td></tr>'")
js=js[:js.rindex('refresh().catch(error => {')]
p.write_text(js,encoding='utf-8')
p=root/'index.html'; html=p.read_text(encoding='utf-8')
html=html.replace('<script src="/app.js" defer></script>','<script src="/app.js" defer></script>\n  <script src="/gestion.js" defer></script>')
html=html.replace('<body>','''<body class="signed-out">
  <section id="login-panel" class="panel login-panel">
    <h1>AbarrotesControl</h1><p>Ingresa con tu cuenta para continuar.</p>
    <form id="login-form"><label>Correo electrónico<input name="email" type="email" autocomplete="username" required maxlength="255"></label>
    <label>Contraseña<input name="password" type="password" autocomplete="current-password" required maxlength="128"></label>
    <button type="submit">Iniciar sesión</button><p id="login-error" role="alert"></p></form>
  </section>''')
html=html.replace('    </nav>','''      <button class="nav" data-view="usuarios">Usuarios</button>
      <button class="nav" data-view="ajustes">Ajustes de inventario</button>
      <button class="nav" data-view="movimientos">Historial de movimientos</button>
      <button class="nav" data-view="historial">Entradas y ventas</button>
    </nav>
    <p id="session-name"></p><button id="logout" class="secondary">Cerrar sesión</button>''')
html=html.replace('  </main>','''
    <section id="editar-producto" class="view" hidden><div class="panel form-panel">
      <h2>Editar producto</h2><p>Guardar reemplaza todos los datos editables (PUT). El stock cambia mediante movimientos.</p>
      <form id="edit-product-form"><input name="id" type="hidden"><div class="form-grid">
      <label>Nombre<input name="nombre" required maxlength="120"></label>
      <label>Categoría<select name="categoriaId" required></select></label>
      <label>Precio<input name="precioVenta" type="number" min="0.01" max="99999999.99" step="0.01" required></label>
      <label>Stock mínimo<input name="stockMinimo" type="number" min="0" step="1" required></label>
      <label>Vencimiento<input name="fechaVencimiento" type="date"></label>
      <label class="checkbox"><input name="activo" type="checkbox">Activo</label></div>
      <button type="submit">Guardar todos los cambios</button></form>
      <form id="price-form" class="lookup"><label>Solo cambiar precio (PATCH)<input name="precioVenta" type="number" min="0.01" max="99999999.99" step="0.01" required></label><button type="submit">Actualizar precio</button></form>
    </div></section>
    <section id="usuarios" class="view" hidden><div class="panel"><h2>Gestión de usuarios</h2>
      <p>Los cambios de cuenta invalidan sus sesiones. No se puede desactivar el último administrador.</p>
      <form id="user-form"><input name="id" type="hidden"><div class="form-grid">
        <label>Nombre<input name="nombre" required maxlength="100"></label>
        <label>Correo<input name="email" type="email" required maxlength="255"></label>
        <label>Rol<select name="rol"><option>Administrador</option><option>Almacen</option><option>Vendedor</option></select></label>
        <label>Contraseña inicial<input name="password" type="password" minlength="12" maxlength="128" autocomplete="new-password" required></label>
        <label class="checkbox"><input name="activo" type="checkbox" checked>Activo</label>
      </div><div class="actions"><button type="submit">Guardar usuario</button><button type="button" id="new-user" class="secondary">Nuevo / cancelar edición</button></div></form>
      <p>Contraseñas: al menos 12 caracteres, mayúscula, minúscula, número y símbolo.</p>
      <div id="users-table" class="table-wrap"></div>
      <form id="password-form" class="lookup"><label>ID de usuario<input name="id" type="number" min="1" required></label><label>Nueva contraseña<input name="password" type="password" minlength="12" maxlength="128" required autocomplete="new-password"></label><button type="submit">Cambiar contraseña</button></form>
    </div></section>
    <section id="ajustes" class="view" hidden><div class="panel"><h2>Ajustar inventario</h2>
      <p>Usa cantidades negativas para pérdidas, roturas y vencimientos. Las correcciones admiten ambos signos. El registro será permanente.</p>
      <form id="adjustment-form"><div class="form-grid">
        <label>Producto<select name="productoId" required></select></label>
        <label>Tipo<select name="tipo"><option>PERDIDA</option><option>ROTURA</option><option>VENCIMIENTO</option><option>CORRECCION</option></select></label>
        <label>Cantidad con signo<input name="cantidad" type="number" step="1" required></label>
        <label>Motivo<input name="motivo" required maxlength="255"></label></div><button type="submit">Confirmar ajuste</button>
      </form><h3>Historial de ajustes</h3><div id="adjustments-table" class="table-wrap"></div>
    </div></section>
    <section id="movimientos" class="view" hidden><div class="panel"><h2>Historial de movimientos</h2>
      <form id="movement-filter"><div class="form-grid">
        <label>Producto<select name="productoId"></select></label>
        <label>Responsable<select name="usuarioId"></select></label>
        <label>Tipo<select name="tipo"><option value="">Todos</option><option>ENTRADA</option><option>VENTA</option><option>AJUSTE</option></select></label>
        <label>Desde<input name="desde" type="datetime-local"></label><label>Hasta<input name="hasta" type="datetime-local"></label>
        <label>Orden<select name="ascendente"><option value="false">Más recientes primero</option><option value="true">Más antiguos primero</option></select></label>
      </div><button type="submit">Filtrar</button></form>
      <div id="movements-table" class="table-wrap"></div><div class="actions"><button id="previous-page" class="secondary">Anterior</button><span id="page-info"></span><button id="next-page" class="secondary">Siguiente</button></div>
      <form id="movement-lookup" class="lookup"><label>ID de movimiento<input name="id" type="number" min="1" required></label><button type="submit">Consultar movimiento</button></form><div id="movement-detail"></div>
    </div></section>
    <section id="historial" class="view" hidden><div class="panel"><h2>Entradas y ventas registradas</h2>
      <label>Tipo<select id="history-kind"></select></label><div id="history-table" class="table-wrap"></div><div id="history-detail"></div>
    </div></section>
  </main>''')
p.write_text(html,encoding='utf-8')
with (root/'styles.css').open('a',encoding='utf-8') as css: css.write('''
/* Sesión y módulos administrativos: conserva la paleta y componentes existentes. */
.signed-out > .sidebar,.signed-out > main{display:none}
.login-panel{width:min(420px,calc(100% - 32px));margin:12vh auto;padding:32px}
.login-panel label{display:block;margin:18px 0}.login-panel button{width:100%}
#login-error{color:#a32b2b;white-space:pre-line}
#session-name{color:#fff;padding:12px;font-size:.85rem}
.row-actions{display:flex;gap:6px;margin-top:8px;flex-wrap:wrap}.row-actions button{font-size:.78rem;padding:6px 9px}
#users-table,#adjustments-table,#movements-table,#history-table{margin-top:24px}
form + form{border-top:1px solid #ddd;margin-top:24px;padding-top:20px}
button:disabled{opacity:.55;cursor:wait}
''')
