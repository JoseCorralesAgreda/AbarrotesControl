"use strict";
let sessionUser = null;
let sessionTimer;
let users = [];
let movementPage = 1;
Object.assign(titles, { usuarios: "Usuarios", ajustes: "Ajustes de inventario", movimientos: "Historial de movimientos", historial: "Entradas y ventas", "editar-producto": "Editar producto" });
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
    document.body.classList.add("signed-out");
    $("#login-panel").hidden = false;
    $("#login-error").textContent = "La sesión terminó. Inicia sesión nuevamente.";
    document.querySelectorAll(".view").forEach(view => view.hidden = true);
    state.products = []; users = [];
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
    document.querySelectorAll("[data-view]").forEach(button => button.hidden = !canView(button.dataset.view));
    $("#history-kind").replaceChildren();
    if (sessionUser.rol !== "Vendedor") $("#history-kind").add(new Option("Entradas", "entradas"));
    if (sessionUser.rol !== "Almacen") $("#history-kind").add(new Option("Ventas", "ventas"));
    showView("inventario");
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
    try { await api("auth/logout", {}, "POST"); expireSession(); $("#login-error").textContent = "Sesión cerrada."; }
    catch (error) { notice(error.message, true); }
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
            showView("editar-producto");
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
        await refresh(); showView("inventario"); notice("Producto actualizado.");
    });
});
$("#price-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        const product = await api("productos/" + $("#edit-product-form").elements.id.value, { precioVenta: Number(form.elements.precioVenta.value) }, "PATCH");
        $("#edit-product-form").elements.precioVenta.value = product.precioVenta;
        await refresh(); notice("Precio actualizado. Los demás campos se conservaron.");
    });
});
function table(headers, rows) {
    return '<table><thead><tr>' + headers.map(x => '<th>' + escapeHtml(x) + '</th>').join("") + '</tr></thead><tbody>' +
        (rows.length ? rows.map(row => '<tr>' + row.map(x => '<td>' + escapeHtml(x) + '</td>').join("") + '</tr>').join("") :
            '<tr><td colspan="' + headers.length + '">No hay registros.</td></tr>') + '</tbody></table>';
}
async function loadUsers() {
    users = await api("usuarios");
    $("#users-table").innerHTML = table(["ID", "Nombre", "Correo", "Rol", "Estado"], users.map(u => [u.id, u.nombre, u.email, u.rol, u.activo ? "Activo" : "Inactivo"]));
    $("#users-table").querySelectorAll("tbody tr").forEach((row, index) => {
        const user = users[index]; if (!user) return;
        const cell = row.insertCell();
        cell.innerHTML = '<div class="row-actions"><button data-user-edit="' + user.id + '">Editar</button><button data-user-status="' + user.id + '">' + (user.activo ? "Desactivar" : "Activar") + '</button></div>';
    });
}
function resetUserForm() {
    const form = $("#user-form"); form.reset(); form.elements.id.value = "";
    form.elements.password.required = true; form.elements.password.disabled = false;
    form.elements.activo.disabled = true;
    $("#password-form").reset();
}
resetUserForm();
$("#new-user").addEventListener("click", resetUserForm);
$("#users-table").addEventListener("click", async event => {
    const edit = event.target.closest("[data-user-edit]"), status = event.target.closest("[data-user-status]");
    try {
        if (edit) {
            const user = await api("usuarios/" + edit.dataset.userEdit), form = $("#user-form");
            ["id", "nombre", "email", "rol"].forEach(key => form.elements[key].value = user[key]);
            form.elements.activo.checked = user.activo; form.elements.activo.disabled = false;
            form.elements.password.value = ""; form.elements.password.required = false; form.elements.password.disabled = true;
            $("#password-form").elements.id.value = user.id;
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
        await loadUsers(); notice("Usuario guardado.");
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
        items.map(a => [a.id, a.producto, a.usuario, a.tipo, a.cantidad, a.motivo, a.fechaAjuste, a.stockResultante ?? "Sin movimiento histórico"]));
}
$("#adjustment-form").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => {
        const cantidad = Number(form.elements.cantidad.value), tipo = form.elements.tipo.value;
        if (!Number.isInteger(cantidad) || !cantidad || (tipo !== "CORRECCION" && cantidad > 0)) throw new Error("Indica una cantidad con signo válido; las bajas deben ser negativas.");
        if (!confirm("¿Registrar este ajuste permanente de " + cantidad + " unidades?")) return;
        const adjustment = await api("ajustes", { productoId: Number(form.elements.productoId.value), tipo, cantidad, motivo: form.elements.motivo.value });
        form.reset(); await refresh(); await loadAdjustments(); notice("Ajuste #" + adjustment.id + " registrado. Stock resultante: " + adjustment.stockResultante);
    });
});
const movementHeaders = ["ID", "Producto", "Responsable", "Tipo", "Cantidad", "Stock resultante", "Referencia", "Fecha"];
const movementRow = m => [m.id, m.producto, m.usuario, m.tipo, (m.cantidad > 0 ? "+" : "") + m.cantidad, m.stockResultante, m.tipo + " #" + m.referenciaId, m.fechaMovimiento];
async function loadMovements() {
    const params = new URLSearchParams();
    new FormData($("#movement-filter")).forEach((value, key) => { if (value) params.set(key, value); });
    params.set("pagina", movementPage); params.set("tamano", 25);
    const page = await api("movimientos?" + params);
    $("#movements-table").innerHTML = table(movementHeaders, page.items.map(movementRow));
    $("#page-info").textContent = "Página " + page.pagina + " · " + page.total + " movimientos";
    $("#previous-page").disabled = page.pagina <= 1;
    $("#next-page").disabled = page.pagina * page.tamano >= page.total;
}
$("#movement-filter").addEventListener("submit", event => { event.preventDefault(); movementPage = 1; submit(event.currentTarget, loadMovements); });
$("#previous-page").addEventListener("click", () => { movementPage--; loadMovements().catch(e => notice(e.message, true)); });
$("#next-page").addEventListener("click", () => { movementPage++; loadMovements().catch(e => notice(e.message, true)); });
$("#movement-lookup").addEventListener("submit", event => {
    event.preventDefault(); const form = event.currentTarget;
    submit(form, async () => { $("#movement-detail").innerHTML = table(movementHeaders, [movementRow(await api("movimientos/" + form.elements.id.value))]); });
});
async function loadHistory() {
    const kind = $("#history-kind").value, items = await api(kind);
    $("#history-detail").replaceChildren();
    $("#history-table").innerHTML = table(["ID", "Fecha", "Información"], items.map(x => [x.id, x.fechaVenta || x.fechaEntrada, kind === "ventas" ? number.format(x.total) : x.proveedorNombre]));
    $("#history-table").querySelectorAll("tbody tr").forEach((row, index) => {
        if (!items[index]) return;
        const button = document.createElement("button"); button.textContent = "Ver detalle";
        button.addEventListener("click", async () => {
            try {
                const result = await api(kind + "/" + items[index].id);
                $("#history-detail").innerHTML = '<h3>Detalle #' + result.id + '</h3>' + table(["Producto", "Cantidad", "Precio / costo", "Subtotal"], result.detalles.map(d => [d.productoNombre, d.cantidad, number.format(d.precioUnitario ?? d.costoUnitario), number.format(d.subtotal ?? d.cantidad * d.costoUnitario)]));
            } catch (error) { notice(error.message, true); }
        }); row.insertCell().append(button);
    });
}
$("#history-kind").addEventListener("change", () => loadHistory().catch(e => notice(e.message, true)));
async function loadModule(name) {
    if (!canView(name)) return;
    if (name === "usuarios") await loadUsers();
    if (name === "ajustes") { await refresh(); await loadAdjustments(); }
    if (name === "historial") await loadHistory();
    if (name === "movimientos") {
        fillSelect($("#movement-filter").elements.productoId, state.products, "Todos");
        fillSelect($("#movement-filter").elements.usuarioId, await api("usuarios"), "Todos");
        await loadMovements();
    }
}
document.querySelectorAll("[data-view]").forEach(button => button.addEventListener("click", () => loadModule(button.dataset.view).catch(e => notice(e.message, true))));
$("#refresh").addEventListener("click", () => {
    const current = [...document.querySelectorAll(".view")].find(view => !view.hidden)?.id;
    loadModule(current).catch(e => notice(e.message, true));
});
if (sessionStorage.getItem("token")) startSession().catch(error => { expireSession(); $("#login-error").textContent = error.message; });
