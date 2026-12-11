
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class Ventas
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string NumeroVenta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar un cliente.")]
    public int ClienteId { get; set; }

    public Cliente? Cliente { get; set; }

    public int? VendedorId { get; set; }

    public Vendedor? Vendedor { get; set; }

    public DateTime FechaVenta { get; set; } = DateTime.Now;

    // FECHA DE VENCIMIENTO DE LA CUENTA
    public DateTime? FechaVencimiento { get; set; }

    public decimal Subtotal { get; set; }

    public decimal PorcentajeItbis { get; set; } = 18m;
    public bool AplicaItbis { get; set; } = true;

    public decimal MontoItbis { get; set; }

    public decimal Total { get; set; }

    [Required(ErrorMessage = "El método de pago es obligatorio.")]
    [StringLength(30)]
    public string MetodoPago { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar una condición de venta.")]
    [StringLength(30)]
    public string CondicionVenta { get; set; } = string.Empty;

    public int? PlazoCreditoDias { get; set; }

    [StringLength(250)]
    public string? Observacion { get; set; }

    [StringLength(30)]
    public string Estado { get; set; } = "Completada";

    // DETALLES DE LA VENTA
    public ICollection<DetalleVentas> Detalles { get; set; }
        = new List<DetalleVentas>();

    // HISTORIAL DE ABONOS
    public ICollection<AbonoVenta> Abonos { get; set; }
        = new List<AbonoVenta>();
}
