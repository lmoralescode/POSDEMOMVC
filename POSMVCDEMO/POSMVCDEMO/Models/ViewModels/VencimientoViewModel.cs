
namespace PuntoVenta.Models.ViewModels;

public class VencimientoViewModel
{
    public string? Buscar { get; set; }

    public string Condicion { get; set; } = "Todas";

    public string Estado { get; set; } = "Todos";

    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }

    public decimal TotalPendiente { get; set; }

    public decimal TotalVencido { get; set; }

    public decimal TotalProximoVencer { get; set; }

    public int CantidadVencidas { get; set; }

    public int CantidadProximas { get; set; }

    public int CantidadPagadas { get; set; }

    public List<VencimientoItemViewModel> Vencimientos { get; set; } = new();
    public List<ActualizarVencimientoViewModel> ConsignacionesSinFecha { get; set; } = new();
}

public class VencimientoItemViewModel
{
    public int VentaId { get; set; }

    public string NumeroVenta { get; set; } = string.Empty;

    public string NombreCliente { get; set; } = string.Empty;

    public DateTime FechaVenta { get; set; }

    public DateTime? FechaVencimiento { get; set; }

    public string CondicionVenta { get; set; } = string.Empty;

    public decimal TotalVenta { get; set; }

    public decimal TotalAbonado { get; set; }

    public decimal SaldoPendiente { get; set; }

    public string Estado { get; set; } = string.Empty;

    public int? DiasRestantes { get; set; }
}
