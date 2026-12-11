
namespace PuntoVenta.Models.ViewModels;

public class HistorialClienteViewModel
{
    public int ClienteId { get; set; }
    public string CodigoCliente { get; set; } = string.Empty;
    public string NombreCliente { get; set; } = string.Empty;
    public string? Cedula { get; set; }
    public string? Telefono { get; set; }

    public int CantidadVentas { get; set; }
    public decimal TotalVentas { get; set; }
    public decimal TotalContado { get; set; }
    public decimal TotalCredito { get; set; }
    public decimal TotalConsignacion { get; set; }
    public decimal TotalAbonado { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal SaldoPendiente { get; set; }

    public List<HistorialVentaClienteViewModel> Ventas { get; set; } = new();
}

public class HistorialVentaClienteViewModel
{
    public int VentaId { get; set; }
    public string NumeroVenta { get; set; } = string.Empty;
    public DateTime FechaVenta { get; set; }
    public string CondicionVenta { get; set; } = string.Empty;
    public decimal TotalVenta { get; set; }
    public decimal TotalAbonado { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal SaldoPendiente { get; set; }
    public string EstadoCuenta { get; set; } = string.Empty;
}

public class HistorialClienteListadoViewModel
{
    public List<HistorialClienteListadoItemViewModel> Clientes { get; set; } = new();
}

public class HistorialClienteListadoItemViewModel
{
    public int Id { get; set; }
    public string CodigoCliente { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Cedula { get; set; }
    public string? Telefono { get; set; }
    public bool Activo { get; set; }
    public int CantidadVentas { get; set; }
}
