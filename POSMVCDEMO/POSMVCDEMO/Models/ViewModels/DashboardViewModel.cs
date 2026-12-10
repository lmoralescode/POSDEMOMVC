
namespace PuntoVenta.Models.ViewModels;

public class DashboardViewModel
{
    public decimal VentasHoy { get; set; }
    public decimal VentasMes { get; set; }

    public int CantidadVentasHoy { get; set; }
    public int CantidadVentasMes { get; set; }

    public int TotalClientes { get; set; }
    public int TotalProductos { get; set; }
    public int TotalUnidadesInventario { get; set; }
    public int ProductosStockBajo { get; set; }

    public decimal TotalCuentasPendientes { get; set; }
    public decimal TotalCuentasVencidas { get; set; }

    public int CantidadCuentasPendientes { get; set; }
    public int CantidadCuentasVencidas { get; set; }

    public decimal AbonosHoy { get; set; }
    public decimal AbonosMes { get; set; }

    public List<Ventas> UltimasVentas { get; set; } = new();

    public List<ProductoMasVendidoViewModel> ProductosMasVendidos { get; set; } = new();

    // DATOS PARA GRAFICOS
    public List<VentaPorDiaViewModel> VentasPorDia { get; set; } = new();

    public List<DistribucionCondicionViewModel> VentasPorCondicion { get; set; } = new();

    public List<EstadoCuentaViewModel> EstadoCuentas { get; set; } = new();
}

public class ProductoMasVendidoViewModel
{
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public int CantidadVendida { get; set; }
    public decimal TotalVendido { get; set; }
}

public class VentaPorDiaViewModel
{
    public string Dia { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class DistribucionCondicionViewModel
{
    public string Condicion { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class EstadoCuentaViewModel
{
    public string Estado { get; set; } = string.Empty;
    public decimal Total { get; set; }
}
