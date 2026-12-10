
document.addEventListener("DOMContentLoaded", function () {

    // ELEMENTOS DEL FORMULARIO
    const tabla = document.getElementById("detalleCompra");
    const botonAgregar = document.getElementById("agregarProducto");
    const aplicaItbis = document.getElementById("AplicaItbis");

    if (!tabla || !botonAgregar) {
        return;
    }

    // CONDICIÓN DE PAGO
    const condicionPago = document.getElementById("CondicionPago");
    const contenedorFecha = document.getElementById("contenedorFechaVencimiento");
    const fechaVencimiento = document.getElementById("FechaVencimiento");

    function actualizarCondicionPago() {

        if (!condicionPago || !contenedorFecha || !fechaVencimiento) {
            return;
        }

        if (condicionPago.value === "Credito") {
            contenedorFecha.style.display = "block";
            fechaVencimiento.required = true;
        } else {
            contenedorFecha.style.display = "none";
            fechaVencimiento.required = false;
            fechaVencimiento.value = "";
        }
    }

    if (condicionPago) {
        condicionPago.addEventListener("change", actualizarCondicionPago);
        actualizarCondicionPago();
    }

    // PRODUCTOS DISPONIBLES
    const productosJson = document.getElementById("productos-json");

    const productos = productosJson
        ? JSON.parse(productosJson.textContent)
        : [];

    // FORMATO DE MONEDA DOMINICANA
    const formatoMoneda = new Intl.NumberFormat("es-DO", {
        style: "currency",
        currency: "DOP",
        minimumFractionDigits: 2
    });

    function obtenerProductosDisponibles() {
        return productos;
    }

    // ACTUALIZAR ÍNDICES DE LOS DETALLES
    function actualizarNombres() {

        const filas = tabla.querySelectorAll(".fila-producto");

        filas.forEach((fila, index) => {

            fila.querySelector(".producto").name =
                `Detalles[${index}].ProductoId`;

            fila.querySelector(".cantidad").name =
                `Detalles[${index}].Cantidad`;

            fila.querySelector(".costo").name =
                `Detalles[${index}].PrecioUnitario`;
        });
    }

    // CALCULAR SUBTOTALES E ITBIS
    function calcularTotales() {

        let subtotalGeneral = 0;

        const filas = tabla.querySelectorAll(".fila-producto");

        filas.forEach(fila => {

            const cantidad = parseFloat(
                fila.querySelector(".cantidad").value
            ) || 0;

            const costo = parseFloat(
                fila.querySelector(".costo").value
            ) || 0;

            const subtotal = cantidad * costo;

            subtotalGeneral += subtotal;

            fila.querySelector(".subtotal-linea").textContent =
                formatoMoneda.format(subtotal);
        });

        // APLICAR O NO EL ITBIS DEL 18 %
        const porcentaje = aplicaItbis && aplicaItbis.checked ? 18 : 0;

        const itbis = subtotalGeneral * porcentaje / 100;

        const total = subtotalGeneral + itbis;

        document.getElementById("subtotalGeneral").textContent =
            formatoMoneda.format(subtotalGeneral);

        document.getElementById("montoItbis").textContent =
            formatoMoneda.format(itbis);

        document.getElementById("totalCompra").textContent =
            formatoMoneda.format(total);
    }

    // AGREGAR UNA NUEVA FILA
    function agregarFila() {

        const index = tabla.querySelectorAll(".fila-producto").length;

        const fila = document.createElement("tr");

        fila.className = "fila-producto";

        let opciones = `
            <option value="">Seleccione producto</option>
        `;

        obtenerProductosDisponibles().forEach(producto => {

            opciones += `
                <option value="${producto.id}"
                        data-costo="${producto.precioCompra}">
                    ${producto.nombre} - Stock: ${producto.stock}
                </option>
            `;
        });

        fila.innerHTML = `
            <td>
                <select name="Detalles[${index}].ProductoId"
                        class="form-select producto-select producto">
                    ${opciones}
                </select>
            </td>

            <td>
                <input name="Detalles[${index}].Cantidad"
                       type="number"
                       min="1"
                       value="1"
                       class="form-control cantidad-input cantidad" />
            </td>

            <td>
                <input name="Detalles[${index}].PrecioUnitario"
                       type="number"
                       min="0.01"
                       step="0.01"
                       value="0.00"
                       class="form-control costo-input costo" />
            </td>

            <td class="subtotal-linea">RD$ 0.00</td>

            <td class="text-center">
                <button type="button"
                        class="btn btn-eliminar eliminar-producto"
                        title="Eliminar producto">
                    <i class="bi bi-trash me-1"></i>
                    Eliminar
                </button>
            </td>
        `;

        tabla.appendChild(fila);

        actualizarNombres();
        calcularTotales();
    }

    botonAgregar.addEventListener("click", agregarFila);

    // SELECCIONAR PRODUCTO Y CARGAR SU COSTO
    tabla.addEventListener("change", function (evento) {

        if (evento.target.classList.contains("producto")) {

            const fila = evento.target.closest(".fila-producto");

            const opcion = evento.target.selectedOptions[0];

            const costo = parseFloat(opcion.dataset.costo) || 0;

            fila.querySelector(".costo").value =
                costo.toFixed(2);

            calcularTotales();
        }
    });

    // RECALCULAR CUANDO CAMBIA CANTIDAD O COSTO
    tabla.addEventListener("input", function (evento) {

        if (
            evento.target.classList.contains("cantidad") ||
            evento.target.classList.contains("costo")
        ) {
            calcularTotales();
        }
    });

    // ELIMINAR PRODUCTO
    tabla.addEventListener("click", function (evento) {

        const boton = evento.target.closest(".eliminar-producto");

        if (!boton) {
            return;
        }

        const filas = tabla.querySelectorAll(".fila-producto");

        if (filas.length <= 1) {
            alert("Debe mantener al menos un producto en la compra.");
            return;
        }

        boton.closest(".fila-producto").remove();

        actualizarNombres();
        calcularTotales();
    });

    // RECALCULAR AL ACTIVAR O DESACTIVAR EL ITBIS
    if (aplicaItbis) {
        aplicaItbis.addEventListener("change", calcularTotales);
    }

    // INICIALIZAR LAS FILAS EXISTENTES
    tabla.querySelectorAll(".fila-producto").forEach(fila => {

        const productoSelect = fila.querySelector(".producto");

        if (productoSelect.value) {

            const opcion = productoSelect.selectedOptions[0];

            if (parseFloat(fila.querySelector(".costo").value) <= 0) {
                fila.querySelector(".costo").value =
                    (parseFloat(opcion.dataset.costo) || 0).toFixed(2);
            }
        }
    });

    actualizarNombres();
    calcularTotales();

});
