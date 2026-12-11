
/**
 * @typedef {Object} ProductoDisponible
 * @property {number} id
 * @property {string} nombre
 * @property {number} precio
 * @property {number} stock
 */

/**
 * @typedef {Object} ProductoVenta
 * @property {number} id
 * @property {string} nombre
 * @property {number} precio
 * @property {number} cantidad
 */

// Obtener los productos enviados desde la vista.
const datosProductos = document.getElementById("productosDatos");

/** @type {ProductoDisponible[]} */
let productosDisponibles = [];

try {
    productosDisponibles = JSON.parse(
        datosProductos?.textContent ?? "[]"
    );
} catch (error) {
    console.error("No se pudieron cargar los productos.", error);
}

// Obtener los elementos HTML.
const selectorProducto = document.getElementById("productoSeleccionado");
const campoCantidad = document.getElementById("cantidadSeleccionada");
const tabla = document.getElementById("tablaProductos");
const formulario = document.getElementById("formVenta");

const subtotalTexto = document.getElementById("subtotalTexto");
const itbisTexto = document.getElementById("itbisTexto");
const totalTexto = document.getElementById("totalTexto");
const botonAgregar = document.getElementById("btnAgregarProducto");

// INTERRUPTOR PARA APLICAR O NO EL ITBIS.
const aplicaItbis = document.getElementById("AplicaItbis");

// Comprobar que los elementos existen y tienen el tipo correcto.
if (
    selectorProducto instanceof HTMLSelectElement &&
    campoCantidad instanceof HTMLInputElement &&
    tabla instanceof HTMLTableSectionElement &&
    formulario instanceof HTMLFormElement &&
    subtotalTexto instanceof HTMLElement &&
    itbisTexto instanceof HTMLElement &&
    totalTexto instanceof HTMLElement &&
    botonAgregar instanceof HTMLButtonElement
) {
    /** @type {ProductoVenta[]} */
    let productosVenta = [];

    /**
     * Formatear importes en pesos dominicanos.
     * @param {number} valor
     * @returns {string}
     */
    const formatoRD = (valor) => {
        return new Intl.NumberFormat("es-DO", {
            style: "currency",
            currency: "DOP"
        }).format(valor);
    };

    // Agregar producto al carrito.
    const agregarProducto = () => {

        const id = Number(selectorProducto.value);
        const cantidad = Number(campoCantidad.value);

        const producto = productosDisponibles.find(
            p => p.id === id
        );

        if (!producto) {
            alert("Seleccione un producto.");
            return;
        }

        if (!Number.isInteger(cantidad) || cantidad < 1) {
            alert("Ingrese una cantidad válida.");
            return;
        }

        const existente = productosVenta.find(
            p => p.id === id
        );

        const cantidadTotal =
            (existente ? existente.cantidad : 0) + cantidad;

        if (cantidadTotal > producto.stock) {
            alert(
                "La cantidad supera las existencias disponibles. " +
                "Disponibles: " + producto.stock
            );
            return;
        }

        if (existente) {
            existente.cantidad += cantidad;
        } else {
            productosVenta.push({
                id: producto.id,
                nombre: producto.nombre,
                precio: producto.precio,
                cantidad: cantidad
            });
        }

        campoCantidad.value = "1";

        actualizarTabla();
    };

    /**
     * Eliminar producto del carrito.
     * @param {number} id
     */
    const eliminarProducto = (id) => {

        productosVenta = productosVenta.filter(
            p => p.id !== id
        );

        actualizarTabla();
    };

    // Actualizar tabla y totales.
    const actualizarTabla = () => {

        tabla.replaceChildren();

        let subtotal = 0;

        productosVenta.forEach((producto, indice) => {

            const importe = producto.precio * producto.cantidad;

            subtotal += importe;

            const fila = document.createElement("tr");

            const celdaProducto = document.createElement("td");
            celdaProducto.textContent = producto.nombre;

            const inputProducto = document.createElement("input");
            inputProducto.type = "hidden";
            inputProducto.name = `Detalles[${indice}].ProductoId`;
            inputProducto.value = String(producto.id);

            celdaProducto.appendChild(inputProducto);

            const celdaCantidad = document.createElement("td");
            celdaCantidad.className = "text-center";
            celdaCantidad.textContent = String(producto.cantidad);

            const inputCantidad = document.createElement("input");
            inputCantidad.type = "hidden";
            inputCantidad.name = `Detalles[${indice}].Cantidad`;
            inputCantidad.value = String(producto.cantidad);

            celdaCantidad.appendChild(inputCantidad);

            const celdaPrecio = document.createElement("td");
            celdaPrecio.className = "text-end";
            celdaPrecio.textContent = formatoRD(producto.precio);

            const celdaSubtotal = document.createElement("td");
            celdaSubtotal.className = "text-end";
            celdaSubtotal.textContent = formatoRD(importe);

            const celdaAccion = document.createElement("td");
            celdaAccion.className = "text-end";

            const botonEliminar = document.createElement("button");
            botonEliminar.type = "button";
            botonEliminar.className = "btn btn-sm btn-outline-danger";
            botonEliminar.textContent = "Eliminar";

            botonEliminar.addEventListener("click", () => {
                eliminarProducto(producto.id);
            });

            celdaAccion.appendChild(botonEliminar);

            fila.append(
                celdaProducto,
                celdaCantidad,
                celdaPrecio,
                celdaSubtotal,
                celdaAccion
            );

            tabla.appendChild(fila);
        });

        if (productosVenta.length === 0) {

            const filaVacia = document.createElement("tr");
            const celdaVacia = document.createElement("td");

            celdaVacia.colSpan = 5;
            celdaVacia.className =
                "text-center text-muted py-4";

            celdaVacia.textContent =
                "No hay productos agregados.";

            filaVacia.appendChild(celdaVacia);
            tabla.appendChild(filaVacia);
        }

        subtotal = Math.round(subtotal * 100) / 100;

        // CALCULAR ITBIS SEGÚN EL INTERRUPTOR.
        const porcentajeItbis =
            aplicaItbis instanceof HTMLInputElement && aplicaItbis.checked
                ? 18
                : 0;

        const itbis = Math.round(
            subtotal * porcentajeItbis / 100 * 100
        ) / 100;

        const total = subtotal + itbis;

        subtotalTexto.textContent = formatoRD(subtotal);
        itbisTexto.textContent = formatoRD(itbis);
        totalTexto.textContent = formatoRD(total);
    };

    // Eventos.
    botonAgregar.addEventListener("click", agregarProducto);

    // Actualizar los cálculos cuando se active o desactive el ITBIS.
    if (aplicaItbis instanceof HTMLInputElement) {
        aplicaItbis.addEventListener("change", actualizarTabla);
    }

    formulario.addEventListener("submit", (evento) => {

        if (productosVenta.length === 0) {
            evento.preventDefault();
            alert("Debe agregar al menos un producto.");
        }

    });

    // Controlar los campos según la condición de venta.
    const condicionVenta = document.getElementById("CondicionVenta");

    const contenedorPlazo = document.getElementById("contenedorPlazoCredito");
    const plazoCredito = document.getElementById("PlazoCreditoDias");

    const contenedorFecha = document.getElementById("contenedorFechaVencimiento");
    const fechaVencimiento = document.getElementById("FechaVencimiento");

    if (condicionVenta instanceof HTMLSelectElement) {

        const actualizarCamposVencimiento = () => {

            const esCredito = condicionVenta.value === "Credito";
            const esConsignacion = condicionVenta.value === "Consignacion";

            // Crédito: mostrar plazo de 30, 45 o 60 días.
            if (
                contenedorPlazo instanceof HTMLElement &&
                plazoCredito instanceof HTMLSelectElement
            ) {
                contenedorPlazo.style.display = esCredito ? "block" : "none";
                plazoCredito.required = esCredito;

                if (!esCredito) {
                    plazoCredito.value = "";
                }
            }

            // Consignación: mostrar fecha de vencimiento manual.
            if (
                contenedorFecha instanceof HTMLElement &&
                fechaVencimiento instanceof HTMLInputElement
            ) {
                contenedorFecha.style.display = esConsignacion ? "block" : "none";
                fechaVencimiento.required = esConsignacion;

                if (!esConsignacion) {
                    fechaVencimiento.value = "";
                }
            }
        };

        condicionVenta.addEventListener("change", actualizarCamposVencimiento);

        // Ejecutar al cargar la pantalla.
        actualizarCamposVencimiento();
    }
}
