
"use strict";

let pestanaAnterior = "";

function imprimirSeccion(id) {
    const pestanaActiva = document.querySelector(
        "#reportesTabs .nav-link.active"
    );

    pestanaAnterior = pestanaActiva
        ? pestanaActiva.getAttribute("data-bs-target") || ""
        : "";

    document.querySelectorAll("#reportesTabsContent .tab-pane")
        .forEach(function (panel) {
            panel.classList.remove("print-target");
        });

    const seccion = document.getElementById(id);

    if (!seccion) {
        return;
    }

    seccion.classList.add("print-target");
    document.body.classList.add("modo-impresion");

    window.print();
}

// Detectar los botones de impresión.
document.addEventListener("click", function (event) {
    const elemento = event.target;

    if (!(elemento instanceof Element)) {
        return;
    }

    const boton = elemento.closest("[data-print-section]");

    if (!boton) {
        return;
    }

    const id = boton.getAttribute("data-print-section");

    if (id) {
        imprimirSeccion(id);
    }
});

// Restaurar la pantalla después de imprimir.
function restaurarReportes() {
    document.body.classList.remove("modo-impresion");

    document.querySelectorAll("#reportesTabsContent .tab-pane")
        .forEach(function (panel) {
            panel.classList.remove("print-target");
        });

    if (pestanaAnterior) {
        const botonAnterior = document.querySelector(
            '#reportesTabs .nav-link[data-bs-target="' + pestanaAnterior + '"]'
        );

        if (botonAnterior) {
            document.querySelectorAll("#reportesTabs .nav-link")
                .forEach(function (boton) {
                    boton.classList.remove("active");
                    boton.setAttribute("aria-selected", "false");
                });

            document.querySelectorAll("#reportesTabsContent .tab-pane")
                .forEach(function (panel) {
                    panel.classList.remove("active", "show");
                });

            botonAnterior.classList.add("active");
            botonAnterior.setAttribute("aria-selected", "true");

            const panelAnterior = document.querySelector(pestanaAnterior);

            if (panelAnterior) {
                panelAnterior.classList.add("active", "show");
            }
        }
    }

    pestanaAnterior = "";
}

window.addEventListener("afterprint", restaurarReportes);
