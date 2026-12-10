
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class Compra
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un proveedor")]
    public int ProveedorId { get; set; }

    public Proveedor? Proveedor { get; set; }

    [Required(ErrorMessage = "El número de compra es obligatorio")]
    [StringLength(50)]
    public string NumeroCompra { get; set; } = string.Empty;

    [StringLength(50)]
    public string? NumeroDocumento { get; set; }

    public DateTime FechaCompra { get; set; } = DateTime.Today;

    [Required]
    [StringLength(20)]
    public string CondicionPago { get; set; } = "Contado";

    public DateTime? FechaVencimiento { get; set; }

    [Range(0, 999999999)]
    public decimal Subtotal { get; set; }

    [Range(0, 999999999)]
    public decimal PorcentajeItbis { get; set; }
    public bool AplicaItbis { get; set; } = true;

    [Range(0, 999999999)]
    public decimal MontoItbis { get; set; }

    [Range(0, 999999999)]
    public decimal Total { get; set; }

    [StringLength(500)]
    public string? Observacion { get; set; }

    [StringLength(30)]
    public string Estado { get; set; } = "Completada";

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public ICollection<DetalleCompra> Detalles { get; set; }
        = new List<DetalleCompra>();

    public ICollection<MovimientoInventario> MovimientosInventario { get; set; }
        = new List<MovimientoInventario>();

    public CuentaPorPagar? CuentaPorPagar { get; set; }
}
