
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class AbonoVenta
{
    public int Id { get; set; }

    // VENTA A LA QUE PERTENECE EL MOVIMIENTO
    public int VentaId { get; set; }

    public Ventas? Venta { get; set; }

    // INFORMACIÓN DEL MOVIMIENTO
    public DateTime FechaAbono { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "El número de recibo es obligatorio.")]
    [StringLength(30)]
    public string NumeroRecibo { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal Monto { get; set; }

    // TIPO DE MOVIMIENTO: ABONO O PAGO
    [Required]
    [StringLength(20)]
    public string TipoMovimiento { get; set; } = "Abono";

    [Required(ErrorMessage = "Debe seleccionar un método de pago.")]
    [StringLength(30)]
    public string MetodoPago { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Observacion { get; set; }
}
