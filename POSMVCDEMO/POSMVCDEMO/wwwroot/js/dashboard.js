
// @ts-nocheck

document.addEventListener("DOMContentLoaded", function () {

    // Obtener los datos enviados desde la vista Razor.
    const elementoDatos = document.getElementById("dashboard-data");

    if (!elementoDatos) {
        console.error("No se encontraron los datos del Dashboard.");
        return;
    }

    const datos = JSON.parse(elementoDatos.textContent);

    // Verificar que Chart.js esté disponible.
    const ChartJS = window.Chart;

    if (!ChartJS) {
        console.error("No se pudo cargar Chart.js.");
        return;
    }

    // Colores del sistema.
    const dorado = "#A88736";
    const doradoClaro = "#D8C58D";
    const negro = "#343434";
    const rojo = "#B94A48";

    // Formato de moneda dominicana.
    const formatoRD = new Intl.NumberFormat("es-DO", {
        style: "currency",
        currency: "DOP",
        minimumFractionDigits: 2
    });

    ChartJS.defaults.font.family = "Arial, sans-serif";
    ChartJS.defaults.color = "#777";

    // ==========================================
    // 1. VENTAS DE LOS ÚLTIMOS 7 DÍAS
    // ==========================================

    const canvasVentas = document.getElementById("graficoVentasDias");

    if (canvasVentas) {
        new ChartJS(canvasVentas, {
            type: "bar",
            data: {
                labels: datos.ventasDias.map(x => x.dia),
                datasets: [{
                    label: "Ventas",
                    data: datos.ventasDias.map(x => x.total),
                    backgroundColor: dorado,
                    hoverBackgroundColor: negro,
                    borderRadius: 7,
                    maxBarThickness: 48
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: context =>
                                " " + formatoRD.format(context.raw)
                        }
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        ticks: {
                            callback: value =>
                                "RD$ " + Number(value).toLocaleString("es-DO")
                        },
                        grid: { color: "#F0EEE9" }
                    },
                    x: {
                        grid: { display: false }
                    }
                }
            }
        });
    }

    // ==========================================
    // 2. VENTAS POR CONDICIÓN
    // ==========================================

    const canvasCondiciones = document.getElementById("graficoCondiciones");

    if (canvasCondiciones) {
        new ChartJS(canvasCondiciones, {
            type: "doughnut",
            data: {
                labels: datos.condiciones.map(x => x.condicion),
                datasets: [{
                    data: datos.condiciones.map(x => x.total),
                    backgroundColor: [dorado, negro, doradoClaro],
                    borderColor: "#FFFFFF",
                    borderWidth: 3,
                    hoverOffset: 9
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: "66%",
                plugins: {
                    legend: {
                        position: "bottom",
                        labels: {
                            usePointStyle: true,
                            padding: 20
                        }
                    },
                    tooltip: {
                        callbacks: {
                            label: context =>
                                context.label + ": " +
                                formatoRD.format(context.raw)
                        }
                    }
                }
            }
        });
    }

    // ==========================================
    // 3. ESTADO DE CUENTAS POR COBRAR
    // ==========================================

    const canvasCuentas = document.getElementById("graficoCuentas");

    if (canvasCuentas) {
        new ChartJS(canvasCuentas, {
            type: "doughnut",
            data: {
                labels: datos.cuentas.map(x => x.estado),
                datasets: [{
                    data: datos.cuentas.map(x => x.total),
                    backgroundColor: [dorado, rojo],
                    borderColor: "#FFFFFF",
                    borderWidth: 3,
                    hoverOffset: 9
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: "66%",
                plugins: {
                    legend: {
                        position: "bottom",
                        labels: {
                            usePointStyle: true,
                            padding: 20
                        }
                    },
                    tooltip: {
                        callbacks: {
                            label: context =>
                                context.label + ": " +
                                formatoRD.format(context.raw)
                        }
                    }
                }
            }
        });
    }

    // ==========================================
    // 4. PRODUCTOS MÁS VENDIDOS
    // ==========================================

    const canvasProductos = document.getElementById("graficoProductos");

    if (canvasProductos) {
        new ChartJS(canvasProductos, {
            type: "bar",
            data: {
                labels: datos.productos.map(x => x.nombre),
                datasets: [{
                    label: "Unidades vendidas",
                    data: datos.productos.map(x => x.cantidadVendida),
                    backgroundColor: dorado,
                    hoverBackgroundColor: negro,
                    borderRadius: 6,
                    maxBarThickness: 35
                }]
            },
            options: {
                indexAxis: "y",
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: context =>
                                " " + context.raw + " unidades",
                            afterLabel: context => {
                                const producto = datos.productos[context.dataIndex];

                                return "Total vendido: " +
                                    formatoRD.format(producto.totalVendido);
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        beginAtZero: true,
                        ticks: { precision: 0 },
                        grid: { color: "#F0EEE9" }
                    },
                    y: {
                        grid: { display: false }
                    }
                }
            }
        });
    }

});
