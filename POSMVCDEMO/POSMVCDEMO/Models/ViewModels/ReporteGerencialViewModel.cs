
namespace PuntoVenta.Models.ViewModels
{
    public class ReporteGerencialViewModel
    {
        // FILTROS
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }

        // RESUMEN DE VENTAS
        public int CantidadVentas { get; set; }
        public decimal TotalVendido { get; set; }
        public decimal TotalSinItbis { get; set; }
        public decimal TotalItbis { get; set; }

        // COBROS
        public decimal TotalCobrado { get; set; }

        // COMPRAS
        public int CantidadCompras { get; set; }
        public decimal TotalComprado { get; set; }

        // RENTABILIDAD
        public decimal CostoMercanciaVendida { get; set; }
        public decimal GananciaBruta { get; set; }
        public decimal MargenGanancia { get; set; }

        // CUENTAS POR COBRAR
        public decimal TotalCuentasPorCobrar { get; set; }

        // CUENTAS POR PAGAR
        public decimal TotalCuentasPorPagar { get; set; }

        // INVENTARIO ACTUAL
        public int TotalProductos { get; set; }
        public int TotalUnidadesInventario { get; set; }
        public decimal ValorInventario { get; set; }
        public int ProductosStockBajo { get; set; }
        public int ProductosAgotados { get; set; }

        // CLIENTES Y PROVEEDORES
        public int TotalClientesActivos { get; set; }
        public int TotalProveedoresActivos { get; set; }
    }
}
