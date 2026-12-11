
document.addEventListener("DOMContentLoaded", function () {
    const formulario = document.getElementById("formEditarVenta");
    const datosEdicion = document.getElementById("datosEdicion");

    if (!formulario || !datosEdicion) {
        return;
    }

    // Datos originales de la venta
    const productos = JSON.parse(
        document.getElementById("productosJson")?.textContent || "[]"
    );

    const detallesIniciales = JSON.parse(
        document.getElementById("detallesJson")?.textContent || "[]"
    );

    const totalAbonado = parseFloat(datosEdicion.dataset.totalAbonado || "0");
    const totalOriginal = parseFloat(datosEdicion.dataset.totalOriginal || "0");

    // Elementos del formulario
    const selectorProducto = document.getElementById("productoSeleccionado");
    const tablaDetalles = document.getElementById("tablaDetalles");
    const botonAgregar = document.getElementById("btnAgregarProducto");

    const subtotalElemento = document.getElementById("subtotalVenta");
    const itbisElemento = document.getElementById("itbisVenta");
    const totalElemento = document.getElementById("totalVenta");
    const saldoElemento = document.getElementById("saldoDespuesAbonos");

    const aplicarItbis = document.getElementById("AplicaItbis");
    const condicionVenta = document.getElementById("CondicionVenta");

    const seccionCredito = document.getElementById("seccionCredito");
    const seccionConsignacion = document.getElementById("seccionConsignacion");

    const porcentajeItbis = 0.18;

    let detalles = detallesIniciales.map(d => ({
        id: Number(d.id),
        nombre: d.nombre,
        precio: Number(d.precio),
        cantidad: Number(d.cantidad)
    }));

    // Existencias originales de cada producto
    const existenciasOriginales = {};

    productos.forEach(producto => {
        existenciasOriginales[Number(producto.id)] = Number(producto.stock);
    });

    detallesIniciales.forEach(detalle => {
        const id = Number(detalle.id);

        if (existenciasOriginales[id] !== undefined) {
            existenciasOriginales[id] += Number(detalle.cantidad);
        }
    });

    function formatoMoneda(valor) {
        return "RD$ " + Number(valor || 0).toLocaleString("es-DO", {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        });
    }

    function obtenerProducto(id) {
        return productos.find(p => Number(p.id) === Number(id));
    }

    function obtenerStockDisponible(id) {
        const stockOriginal = existenciasOriginales[Number(id)] ?? 0;
        const cantidadEnCarrito = detalles
            .filter(d => Number(d.id) === Number(id))
            .reduce((total, d) => total + d.cantidad, 0);

        return stockOriginal - cantidadEnCarrito;
    }

    function renderizarDetalles() {
        if (!tablaDetalles) return;

        tablaDetalles.innerHTML = "";

        detalles.forEach((detalle, indice) => {
            const fila = document.createElement("tr");

            fila.innerHTML = `
                <td>
                    <strong>${escaparHtml(detalle.nombre)}</strong>
                    <input type="hidden"
                           name="Detalles[${indice}].ProductoId"
                           value="${detalle.id}">
                </td>

                <td>
                    <input type="number"
                           class="form-control cantidad-detalle"
                           name="Detalles[${indice}].Cantidad"
                           value="${detalle.cantidad}"
                           min="1"
                           step="1"
                           data-indice="${indice}">
                </td>

                <td>
                    <input type="number"
                           class="form-control precio-detalle"
                           name="Detalles[${indice}].PrecioUnitario"
                           value="${detalle.precio.toFixed(2)}"
                           min="0.01"
                           step="0.01"
                           data-indice="${indice}">
                </td>

                <td class="text-end subtotal-detalle">
                    ${formatoMoneda(detalle.cantidad * detalle.precio)}
                </td>

                <td class="text-center">
                    <button type="button"
                            class="btn btn-sm btn-outline-danger eliminar-detalle"
                            data-indice="${indice}">
                        Eliminar
                    </button>
                </td>
            `;

            tablaDetalles.appendChild(fila);
        });

        actualizarTotales();
    }

    function escaparHtml(texto) {
        return String(texto ?? "").replace(/[&<>"']/g, caracter => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#039;"
        })[caracter]);
    }

    function actualizarTotales() {
        let subtotal = 0;

        detalles.forEach(detalle => {
            subtotal += detalle.cantidad * detalle.precio;
        });

        const aplica = aplicarItbis ? aplicarItbis.checked : true;
        const montoItbis = aplica ? subtotal * porcentajeItbis : 0;
        const total = subtotal + montoItbis;
        const saldo = total - totalAbonado;

        if (subtotalElemento) {
            subtotalElemento.textContent = formatoMoneda(subtotal);
        }

        if (itbisElemento) {
            itbisElemento.textContent = formatoMoneda(montoItbis);
        }

        if (totalElemento) {
            totalElemento.textContent = formatoMoneda(total);
        }

        if (saldoElemento) {
            saldoElemento.textContent = formatoMoneda(saldo);
            saldoElemento.classList.toggle("text-danger", saldo < 0);
        }

        const botonGuardar = formulario.querySelector(
            'button[type="submit"], input[type="submit"]'
        );

        const totalInvalido = total < totalAbonado;
        const detallesInvalidos = detalles.length === 0;

        if (botonGuardar) {
            botonGuardar.disabled = totalInvalido || detallesInvalidos;
        }
    }

    function agregarProducto() {
        if (!selectorProducto) return;

        const id = Number(selectorProducto.value);

        if (!id) {
            alert("Seleccione un producto.");
            return;
        }

        const producto = obtenerProducto(id);

        if (!producto) {
            alert("No se encontró el producto seleccionado.");
            return;
        }

        const stockDisponible = obtenerStockDisponible(id);

        if (stockDisponible < 1) {
            alert("No hay existencias disponibles para agregar este producto.");
            return;
        }

        const existente = detalles.find(d => d.id === id);

        if (existente) {
            existente.cantidad++;
        } else {
            detalles.push({
                id: id,
                nombre: producto.nombre,
                precio: Number(producto.precio),
                cantidad: 1
            });
        }

        renderizarDetalles();
        selectorProducto.value = "";
    }

    if (botonAgregar) {
        botonAgregar.addEventListener("click", agregarProducto);
    }

    if (tablaDetalles) {
        tablaDetalles.addEventListener("input", function (evento) {
            const indice = Number(evento.target.dataset.indice);

            if (!Number.isInteger(indice) || !detalles[indice]) {
                return;
            }

            if (evento.target.classList.contains("cantidad-detalle")) {
                const cantidad = Number(evento.target.value);

                if (!Number.isInteger(cantidad) || cantidad < 1) {
                    return;
                }

                const id = detalles[indice].id;
                const stockMaximo = existenciasOriginales[id] ?? 0;

                const cantidadOtros = detalles
                    .filter((d, i) => d.id === id && i !== indice)
                    .reduce((total, d) => total + d.cantidad, 0);

                if (cantidad + cantidadOtros > stockMaximo) {
                    alert("La cantidad supera las existencias disponibles.");
                    evento.target.value = detalles[indice].cantidad;
                    return;
                }

                detalles[indice].cantidad = cantidad;
            }

            if (evento.target.classList.contains("precio-detalle")) {
                const precio = Number(evento.target.value);

                if (!Number.isFinite(precio) || precio <= 0) {
                    return;
                }

                detalles[indice].precio = precio;
            }

            actualizarFila(indice);
            actualizarTotales();
        });

        tablaDetalles.addEventListener("click", function (evento) {
            const boton = evento.target.closest(".eliminar-detalle");

            if (!boton) return;

            const indice = Number(boton.dataset.indice);

            if (!Number.isInteger(indice)) return;

            detalles.splice(indice, 1);
            renderizarDetalles();
        });
    }

    function actualizarFila(indice) {
        const filas = tablaDetalles.querySelectorAll("tr");
        const fila = filas[indice];

        if (!fila) return;

        const subtotal = detalles[indice].cantidad * detalles[indice].precio;
        const celda = fila.querySelector(".subtotal-detalle");

        if (celda) {
            celda.textContent = formatoMoneda(subtotal);
        }
    }

    function actualizarCondicionVenta() {
        const condicion = condicionVenta?.value;

        if (seccionCredito) {
            seccionCredito.hidden = condicion !== "Credito";
        }

        if (seccionConsignacion) {
            seccionConsignacion.hidden = condicion !== "Consignacion";
        }
    }

    if (aplicarItbis) {
        aplicarItbis.addEventListener("change", actualizarTotales);
    }

    if (condicionVenta) {
        condicionVenta.addEventListener("change", actualizarCondicionVenta);
    }

    formulario.addEventListener("submit", function (evento) {
        const subtotal = detalles.reduce(
            (total, d) => total + d.cantidad * d.precio,
            0
        );

        const total = subtotal +
            (aplicarItbis?.checked ? subtotal * porcentajeItbis : 0);

        if (detalles.length === 0) {
            evento.preventDefault();
            alert("La venta debe tener al menos un producto.");
            return;
        }

        if (total < totalAbonado) {
            evento.preventDefault();
            alert(
                "No puede guardar la venta con un total inferior a los abonos registrados: " +
                formatoMoneda(totalAbonado)
            );
            return;
        }

        if (detalles.some(d =>
            !Number.isInteger(d.cantidad) ||
            d.cantidad < 1 ||
            !Number.isFinite(d.precio) ||
            d.precio <= 0
        )) {
            evento.preventDefault();
            alert("Revise las cantidades y los precios de los productos.");
        }
    });

    renderizarDetalles();
    actualizarCondicionVenta();
});
