
namespace PuntoVenta.Models.ViewModels;

public class CuentaPorCobrarViewModel
{
    public string? Buscar { get; set; }

    public string Condicion { get; set; } = "Todas";

    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }

    public decimal TotalPendiente { get; set; }

    public decimal TotalCredito { get; set; }

    public decimal TotalConsignacion { get; set; }

    public int CantidadCuentas { get; set; }

    public List<CuentaPorCobrarItemViewModel> Cuentas { get; set; }
        = new();
}

public class CuentaPorCobrarItemViewModel
{
    public int VentaId { get; set; }

    public string NumeroVenta { get; set; } = string.Empty;

    public string NombreCliente { get; set; } = string.Empty;

    public DateTime FechaVenta { get; set; }

    public string CondicionVenta { get; set; } = string.Empty;

    public decimal TotalVenta { get; set; }

    public decimal TotalAbonado { get; set; }

    public decimal SaldoPendiente { get; set; }

    public string EstadoCuenta { get; set; } = string.Empty;

    public decimal TotalPagado { get; set; }
}
