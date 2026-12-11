
namespace PuntoVenta.Models.ViewModels;

public class ReporteVendedoresViewModel
{
    // FILTROS DEL REPORTE
    public int? VendedorId { get; set; }

    public DateTime? FechaDesde { get; set; }

    public DateTime? FechaHasta { get; set; }

    // RESULTADOS POR VENDEDOR
    public List<ReporteVendedorItemViewModel> Vendedores { get; set; }
        = new();

    // TOTALES GENERALES
    public int TotalVentas { get; set; }

    public decimal MontoTotalVentas { get; set; }

    public decimal TotalComisionesGeneradas { get; set; }

    public decimal TotalComisionesPagadas { get; set; }

    public decimal TotalComisionesPendientes { get; set; }
}

public class ReporteVendedorItemViewModel
{
    public int VendedorId { get; set; }

    public string NombreVendedor { get; set; } = string.Empty;

    public int CantidadVentas { get; set; }

    public decimal TotalVentas { get; set; }

    public decimal ComisionesGeneradas { get; set; }

    public decimal ComisionesPagadas { get; set; }

    public decimal ComisionesPendientes { get; set; }
}
