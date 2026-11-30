"use strict";
let sessionUser = null;
let sessionTimer;
let users = [];
let movementPage = 1;
let entries = [], historyItems = [];
let historyRequest = 0, movementRequest = 0;
Object.assign(titles, { consulta: "Consultar entradas", usuarios: "Usuarios", ajustes: "Ajustes de inventario", movimientos: "Historial de movimientos", historial: "Historial de operaciones", "editar-producto": "Editar producto" });
const permissions = {
    Administrador: ["inventario", "producto", "editar-producto", "stock", "usuarios", "movimientos", "historial", "consulta"],
    Almacen: ["inventario", "entrada", "consulta", "stock", "ajustes", "historial"],
    Vendedor: ["inventario", "venta", "stock", "historial"]
};
function canView(name) { return !!sessionUser && permissions[sessionUser.rol]?.includes(name); }
function expireSession() {
    sessionStorage.removeItem("token");
    sessionStorage.removeItem("expires");
    clearTimeout(sessionTimer);
    sessionUser = null;
    ++viewRequest; ++stockRequest; ++historyRequest; ++movementRequest; ++entryDetailRequest;
    document.body.classList.add("signed-out");
    $("#login-panel").hidden = false;
    $("#login-error").textContent = "La sesión terminó. Inicia sesión nuevamente.";
    document.querySelectorAll(".view").forEach(view => view.hidden = true);
    Object.keys(state).forEach(key => state[key] = []);
    users = []; entries = []; historyItems = []; movementPage = 1;
    document.querySelectorAll("main form").forEach(form => form.reset());
    $("#edit-product-form").elements.id.value = "";
    document.querySelectorAll("main details").forEach(detail => detail.open = false);
    ["#search", "#entry-search", "#history-search", "#stock-search"].forEach(selector => $(selector).value = "");
    ["#filter-category", "#filter-status", "#stock-category", "#alert-type"].forEach(selector => $(selector).value = "");
    ["#filter-low", "#stock-only-alerts"].forEach(selector => $(selector).checked = false);
    ["#products", "#entries-table", "#users-table", "#history-table", "#history-detail", "#movements-table", "#movement-detail", "#adjustments-table", "#entry-result", "#sale-result", "#sale-alerts", "#stock-products", "#alert-list"].forEach(selector => $(selector).replaceChildren());
    ["#entry-result", "#sale-result", "#sale-alerts"].forEach(selector => $(selector).hidden = true);
    $("#details").replaceChildren(); addDetail(); updateTotal();
    $("#sale-details").replaceChildren(); addSaleRow();
    $("#entry-form").elements.fechaEntrada.value = today();
    resetUserForm();
    notice("");
    $("#refresh").disabled = false;
    document.title = "Iniciar sesión · AbarrotesControl";
}
async function startSession() {
    sessionUser = await api("auth/me");
    const expires = Date.parse(sessionStorage.getItem("expires"));
    if (!Number.isFinite(expires) || expires <= Date.now()) return expireSession();
    clearTimeout(sessionTimer);
    sessionTimer = setTimeout(expireSession, Math.min(expires - Date.now(), 2147483647));
    $("#login-panel").hidden = true;
    document.body.classList.remove("signed-out");
    $("#session-name").textContent = sessionUser.nombre + " · " + sessionUser.rol;
    $("#role-guide").textContent = {
        Administrador: "Administración: crea y actualiza productos, gestiona usuarios y revisa las operaciones. Almacén registra la mercadería y los ajustes; el vendedor registra las ventas.",
        Almacen: "Almacén: registra la mercadería que llega para sumar existencias. Después puedes consultar cada entrada, revisar alertas y registrar ajustes por pérdidas o correcciones.",
        Vendedor: "Ventas: revisa las existencias, registra las ventas y consulta sus comprobantes. Si falta mercadería, solicita su reposición a almacén."
    }[sessionUser.rol];
    document.querySelectorAll("[data-view]").forEach(button => button.hidden = !canView(button.dataset.view));
    $("#history-kind").replaceChildren();
    if (sessionUser.rol !== "Vendedor") $("#history-kind").add(new Option("Entradas", "entradas"));
    if (sessionUser.rol !== "Almacen") $("#history-kind").add(new Option("Ventas", "ventas"));
    showView("inventario", false);
    await refresh();
}
$("#login-form").addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget, button = form.querySelector("button");
    button.disabled = true; $("#login-error").textContent = "";
    try {
        const data = await api("auth/login", { email: form.elements.email.value, password: form.elements.password.value });
        sessionStorage.setItem("token", data.token);
        sessionStorage.setItem("expires", data.expira);
        form.elements.password.value = "";
        await startSession();
    } catch (error) { $("#login-error").textContent = error.message; notice(error.message, true); }
    finally { button.disabled = false; }
});
$("#logout").addEventListener("click", async () => {
    $("#logout").disabled = true;
    try { await api("auth/logout", {}, "POST"); expireSession(); $("#login-error").textContent = "Sesión cerrada."; }
    catch (error) { notice(error.message, true); }
    finally { $("#logout").disabled = false; }
});
function productActions(product) {
    if (sessionUser?.rol !== "Administrador") return "";
    return '<div class="row-actions"><button data-edit-product="' + product.id + '">Editar</button>' +
        (product.activo ? '<button class="secondary" data-delete-product="' + product.id + '">Desactivar</button>' : "") + '</div>';
}
$("#products").addEventListener("click", async event => {
    const edit = event.target.closest("[data-edit-product]"), remove = event.target.closest("[data-delete-product]");
    try {
        if (edit) {
            const product = await api("productos/" + edit.dataset.editProduct), form = $("#edit-product-form");
            fillSelect(form.elements.categoriaId, state.categories, "Selecciona una categoría");
            ["id", "nombre", "categoriaId", "precioVenta", "stockMinimo", "fechaVencimiento"].forEach(key => form.elements[key].value = product[key] ?? "");
            form.elements.activo.checked = product.activo;
            $("#price-form").elements.precioVenta.value = product.precioVenta;
            showView("editar-producto", false);
        }
        if (remove && confirm("¿Desactivar este producto? Sus registros históricos se conservarán.")) {
            await api("productos/" + remove.dataset.deleteProduct, undefined, "DELETE");
            await refresh(); notice("Producto desactivado.");
        }
    } catch (error) { notice(error.message, true); }
});
$("#edit-product-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        await api("productos/" + form.elements.id.value, {
            nombre: form.elements.nombre.value, categoriaId: Number(form.elements.categoriaId.value),
            precioVenta: Number(form.elements.precioVenta.value), stockMinimo: Number(form.elements.stockMinimo.value),
            fechaVencimiento: form.elements.fechaVencimiento.value || null, activo: form.elements.activo.checked
        }, "PUT");
        showView("inventario", false); notice("Producto actualizado.");
        try { await refresh(); } catch { notice("El producto se guardó. Pulsa Actualizar datos para recargar el inventario.", true); }
    });
});
$("#price-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        const product = await api("productos/" + $("#edit-product-form").elements.id.value, { precioVenta: Number(form.elements.precioVenta.value) }, "PATCH");
        $("#edit-product-form").elements.precioVenta.value = product.precioVenta;
        notice("Precio actualizado. Los demás campos se conservaron.");
        try { await refresh(); } catch { notice("El precio se guardó. Pulsa Actualizar datos para recargar el inventario.", true); }
    });
});
function table(headers, rows) {
    return '<table><thead><tr>' + headers.map(x => '<th>' + escapeHtml(x) + '</th>').join("") + '</tr></thead><tbody>' +
        (rows.length ? rows.map(row => '<tr>' + row.map(x => '<td>' + escapeHtml(x) + '</td>').join("") + '</tr>').join("") :
            '<tr><td colspan="' + headers.length + '">No hay registros.</td></tr>') + '</tbody></table>';
}
async function loadUsers() {
    users = await api("usuarios");
    fillSelect($("#password-form").elements.id, users.map(u => ({ id: u.id, nombre: u.nombre + " · " + u.email })), "Selecciona un usuario");
    $("#users-table").innerHTML = table(["ID", "Nombre", "Correo", "Rol", "Estado"], users.map(u => [u.id, u.nombre, u.email, u.rol, u.activo ? "Activo" : "Inactivo"]));
    $("#users-table").querySelectorAll("tbody tr").forEach((row, index) => {
        const user = users[index]; if (!user) return;
        const cell = row.insertCell();
        cell.innerHTML = '<div class="row-actions"><button data-user-edit="' + user.id + '">Editar</button><button data-user-status="' + user.id + '">' + (user.activo ? "Desactivar" : "Activar") + '</button></div>';
    });
    if (users.length) $("#users-table thead tr").insertAdjacentHTML("beforeend", "<th>Acciones</th>");
}
function resetUserForm() {
    const form = $("#user-form"); form.reset(); form.elements.id.value = "";
    form.elements.password.required = true; form.elements.password.disabled = false;
    form.elements.activo.disabled = true;
    $("#password-form").reset();
    $("#user-form-title").textContent = "Crear usuario";
}
resetUserForm();
$("#new-user").addEventListener("click", resetUserForm);
$("#users-table").addEventListener("click", async event => {
    const edit = event.target.closest("[data-user-edit]"), status = event.target.closest("[data-user-status]");
    try {
        if (edit) {
            const form = $("#user-form"), fields = [...form.elements];
            const disabled = fields.map(field => field.disabled);
            fields.forEach(field => field.disabled = true);
            let user;
            try { user = await api("usuarios/" + edit.dataset.userEdit); }
            finally { fields.forEach((field, index) => field.disabled = disabled[index]); }
            ["id", "nombre", "email", "rol"].forEach(key => form.elements[key].value = user[key]);
            form.elements.activo.checked = user.activo; form.elements.activo.disabled = false;
            form.elements.password.value = ""; form.elements.password.required = false; form.elements.password.disabled = true;
            $("#password-form").elements.id.value = user.id;
            $("#user-form-title").textContent = "Editar usuario: " + user.nombre;
            form.scrollIntoView({ block: "center" });
        }
        if (status) {
            const user = users.find(u => u.id === Number(status.dataset.userStatus));
            if (!confirm((user.activo ? "¿Desactivar" : "¿Activar") + " la cuenta de " + user.nombre + "?")) return;
            if (user.activo) await api("usuarios/" + user.id, undefined, "DELETE");
            else await api("usuarios/" + user.id, { activo: true }, "PATCH");
            await loadUsers(); notice("Estado de la cuenta actualizado.");
        }
    } catch (error) { notice(error.message, true); }
});
$("#user-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        const id = form.elements.id.value;
        const dto = { nombre: form.elements.nombre.value, email: form.elements.email.value, rol: form.elements.rol.value };
        if (id) dto.activo = form.elements.activo.checked; else dto.password = form.elements.password.value;
        await api("usuarios" + (id ? "/" + id : ""), dto, id ? "PUT" : "POST");
        resetUserForm();
        if (Number(id) === sessionUser.id) return expireSession();
        notice("Usuario guardado.");
        try { await loadUsers(); }
        catch { notice("El usuario se guardó. Pulsa Actualizar datos para recargar la lista.", true); }
    });
});
$("#password-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        const id = Number(form.elements.id.value);
        await api("usuarios/" + id, { password: form.elements.password.value }, "PATCH");
        form.reset(); if (id === sessionUser.id) return expireSession(); notice("Contraseña actualizada; sesiones anteriores invalidadas.");
    });
});
async function loadAdjustments() {
    fillSelect($("#adjustment-form").elements.productoId, state.products.filter(p => p.activo), "Selecciona un producto");
    const items = await api("ajustes");
    $("#adjustments-table").innerHTML = table(["ID", "Producto", "Responsable", "Tipo", "Cantidad", "Motivo", "Fecha", "Stock resultante"],
        items.map(a => [a.id, a.producto, a.usuario, a.tipo, a.cantidad, a.motivo, displayDate(a.fechaAjuste), a.stockResultante ?? "Sin movimiento histórico"]));
}
$("#adjustment-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        const cantidad = Number(form.elements.cantidad.value), tipo = form.elements.tipo.value;
        if (!Number.isInteger(cantidad) || !cantidad || (tipo !== "CORRECCION" && cantidad > 0)) throw new Error("Indica una cantidad con signo válido; las bajas deben ser negativas.");
        if (!confirm("¿Registrar este ajuste permanente de " + cantidad + " unidades?")) return;
        const adjustment = await api("ajustes", { productoId: Number(form.elements.productoId.value), tipo, cantidad, motivo: form.elements.motivo.value });
        form.reset(); notice("Ajuste #" + adjustment.id + " registrado. Stock resultante: " + adjustment.stockResultante);
        try { await refresh(); await loadAdjustments(); } catch { notice("El ajuste #" + adjustment.id + " se guardó. Pulsa Actualizar datos para recargar el historial.", true); }
    });
});
const movementHeaders = ["ID", "Producto", "Responsable", "Tipo", "Cantidad", "Stock resultante", "Referencia", "Fecha"];
const movementRow = m => [m.id, m.producto, m.usuario, m.tipo, (m.cantidad > 0 ? "+" : "") + m.cantidad, m.stockResultante, m.tipo + " #" + m.referenciaId, displayDate(m.fechaMovimiento)];
async function loadMovements() {
    const request = ++movementRequest;
    const form = $("#movement-filter");
    if (form.elements.desde.value && form.elements.hasta.value && form.elements.desde.value > form.elements.hasta.value)
        throw new Error("La fecha Desde debe ser anterior o igual a Hasta.");
    const params = new URLSearchParams();
    new FormData($("#movement-filter")).forEach((value, key) => { if (value) params.set(key, value); });
    params.set("pagina", movementPage); params.set("tamano", 25);
    const page = await api("movimientos?" + params);
    if (request !== movementRequest) return;
    $("#movements-table").innerHTML = table(movementHeaders, page.items.map(movementRow));
    $("#page-info").textContent = "Página " + page.pagina + " · " + page.total + " movimientos";
    $("#previous-page").disabled = page.pagina <= 1;
    $("#next-page").disabled = page.pagina * page.tamano >= page.total;
}
$("#movement-filter").addEventListener("submit", event => { event.preventDefault(); movementPage = 1; submit(event.currentTarget, loadMovements); });
async function changeMovementPage(change) {
    const previous = movementPage;
    movementPage = Math.max(1, movementPage + change);
    $("#previous-page").disabled = true; $("#next-page").disabled = true;
    try { await loadMovements(); } catch (error) {
        movementPage = previous; notice(error.message, true);
        $("#previous-page").disabled = previous <= 1; $("#next-page").disabled = false;
    }
}
$("#previous-page").addEventListener("click", () => changeMovementPage(-1));
$("#next-page").addEventListener("click", () => changeMovementPage(1));
$("#movement-lookup").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => { $("#movement-detail").replaceChildren(); $("#movement-detail").innerHTML = table(movementHeaders, [movementRow(await api("movimientos/" + form.elements.id.value))]); });
});
async function loadHistory() {
    const request = ++historyRequest, kind = $("#history-kind").value;
    $("#history-detail").replaceChildren();
    $("#history-table").textContent = "Cargando operaciones…";
    historyItems = [];
    const items = await api(kind);
    if (request !== historyRequest) return;
    historyItems = items;
    $("#history-help").textContent = kind === "ventas" ? "Últimas 50 ventas, de la más reciente a la más antigua. Puedes consultar ventas anteriores por su número debajo de la lista." : "Últimas 100 entradas. Puedes consultar entradas anteriores por su número debajo de la lista.";
    renderHistory();
}
function matchesOperation(item, search) {
    return [item.id, item.proveedorNombre, item.nroDocumento, ...(item.detalles || []).map(d => d.productoNombre)].join(" ").toLocaleLowerCase("es").includes(search);
}
function renderHistory() {
    const kind = $("#history-kind").value;
    const search = $("#history-search").value.trim().toLocaleLowerCase("es");
    const items = historyItems.filter(item => matchesOperation(item, search));
    $("#history-table").innerHTML = table(["Número", "Fecha", kind === "ventas" ? "Total (Bs)" : "Proveedor", ...(kind === "entradas" ? ["Documento", "Total (Bs)"] : [])], items.map(x => [x.id, displayDate(x.fechaVenta || x.fechaEntrada), kind === "ventas" ? money(x.total) : x.proveedorNombre, ...(kind === "entradas" ? [x.nroDocumento || "Sin documento", money(x.detalles.reduce((sum, d) => sum + d.cantidad * d.costoUnitario, 0))] : [])]));
    $("#history-table").querySelectorAll("tbody tr").forEach((row, index) => {
        if (!items[index]) return;
        const button = document.createElement("button"); button.textContent = "Ver detalle";
        button.addEventListener("click", async () => {
            const request = ++historyRequest;
            button.disabled = true;
            $("#history-detail").replaceChildren();
            try {
                const result = await api(kind + "/" + items[index].id);
                if (request !== historyRequest) return;
                renderHistoryDetail(result, kind);
            } catch (error) { if (request === historyRequest) notice(error.message, true); }
            finally { button.disabled = false; }
        }); row.insertCell().append(button);
    });
    if (items.length) $("#history-table thead tr").insertAdjacentHTML("beforeend", "<th>Acciones</th>");
}
$("#history-kind").addEventListener("change", () => loadHistory().catch(e => notice(e.message, true)));
$("#history-search").addEventListener("input", renderHistory);
function renderHistoryDetail(result, kind) {
    const total = result.total ?? result.detalles.reduce((sum, d) => sum + d.cantidad * d.costoUnitario, 0);
    $("#history-detail").innerHTML = '<h3>Detalle #' + result.id + ' · ' + (kind === "ventas" ? "Venta" : "Entrada") + '</h3><p>Fecha: ' + escapeHtml(displayDate(result.fechaVenta || result.fechaEntrada)) + (kind === "entradas" ? ' · Proveedor: ' + escapeHtml(result.proveedorNombre) + ' · Documento: ' + escapeHtml(result.nroDocumento || "Sin documento") : '') + '</p>' + table(["Producto", "Cantidad", "Precio / costo (Bs)", "Subtotal (Bs)"], result.detalles.map(d => [d.productoNombre, d.cantidad, number.format(d.precioUnitario ?? d.costoUnitario), number.format(d.subtotal ?? d.cantidad * d.costoUnitario)])) + '<p class="entry-total">Total <strong>' + money(total) + '</strong></p>';
    $("#history-detail").scrollIntoView({ block: "start", behavior: "smooth" });
}
$("#history-lookup").addEventListener("submit", event => {
    event.preventDefault();
    const form = event.currentTarget;
    submit(form, async () => {
        const request = ++historyRequest, kind = $("#history-kind").value;
        $("#history-detail").replaceChildren();
        const result = await api(kind + "/" + form.elements.id.value);
        if (request === historyRequest) renderHistoryDetail(result, kind);
    });
});
async function loadEntries() {
    entries = await api("entradas");
    renderEntries();
}
function renderEntries() {
    const search = $("#entry-search").value.trim().toLocaleLowerCase("es");
    const items = entries.filter(item => matchesOperation(item, search));
    $("#entries-table").innerHTML = table(["Entrada", "Fecha", "Proveedor", "Documento", "Total (Bs)"], items.map(x => ["#" + x.id, displayDate(x.fechaEntrada), x.proveedorNombre, x.nroDocumento || "Sin documento", number.format(x.detalles.reduce((sum, d) => sum + d.cantidad * d.costoUnitario, 0))]));
    if (!items.length) $("#entries-table td").textContent = entries.length ? "No hay entradas que coincidan con tu búsqueda." : "Todavía no hay entradas. Almacén debe registrar la mercadería recibida para que aparezca aquí.";
    if (items.length) $("#entries-table thead tr").insertAdjacentHTML("beforeend", "<th>Acciones</th>");
    $("#entries-table").querySelectorAll("tbody tr").forEach((row, index) => {
        if (!items[index]) return;
        const button = document.createElement("button"); button.textContent = "Ver entrada";
        button.addEventListener("click", async () => {
            button.disabled = true;
            $("#entry-result").hidden = true; notice("");
            try {
                await openEntry(items[index].id);
                $("#entry-result").scrollIntoView({ block: "start", behavior: "smooth" });
            } catch (error) { notice(error.message, true); }
            finally { button.disabled = false; }
        });
        row.insertCell().append(button);
    });
}
$("#entry-search").addEventListener("input", renderEntries);
async function loadModule(name) {
    if (!canView(name)) return;
    if (["inventario", "producto", "entrada", "venta", "editar-producto"].includes(name)) await refresh();
    if (name === "stock") await refreshStock();
    if (name === "consulta") {
        await loadEntries();
        if (!$("#entry-result").hidden && $("#lookup-form").elements.id.value) {
            const id = $("#lookup-form").elements.id.value;
            await openEntry(id);
        }
    }
    if (name === "usuarios") await loadUsers();
    if (name === "ajustes") { await refresh(); await loadAdjustments(); }
    if (name === "historial") await loadHistory();
    if (name === "movimientos") {
        await refresh();
        fillSelect($("#movement-filter").elements.productoId, state.products, "Todos");
        fillSelect($("#movement-filter").elements.usuarioId, await api("usuarios"), "Todos");
        await loadMovements();
    }
}
if (sessionStorage.getItem("token")) startSession().catch(error => { expireSession(); $("#login-error").textContent = error.message; });
