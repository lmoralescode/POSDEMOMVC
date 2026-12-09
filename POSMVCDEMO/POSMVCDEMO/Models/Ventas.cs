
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

    public DateTime FechaVenta { get; set; } = DateTime.Now;

    public decimal Subtotal { get; set; }

    public decimal PorcentajeItbis { get; set; } = 18m;

    public decimal MontoItbis { get; set; }

    public decimal Total { get; set; }

    [Required(ErrorMessage = "El método de pago es obligatorio.")]
    [StringLength(30)]
    public string MetodoPago { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar una condición de venta.")]
    [StringLength(30)]
    public string CondicionVenta { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Observacion { get; set; }

    [StringLength(30)]
    public string Estado { get; set; } = "Completada";

    public ICollection<DetalleVentas> Detalles { get; set; }
        = new List<DetalleVentas>();
}
