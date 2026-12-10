
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class AbonoCuentaPorPagar
{
    public int Id { get; set; }

    public int CuentaPorPagarId { get; set; }

    public CuentaPorPagar? CuentaPorPagar { get; set; }

    [Range(0.01, 999999999,
        ErrorMessage = "El abono debe ser mayor que cero.")]
    public decimal Monto { get; set; }

    public DateTime FechaPago { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Debe seleccionar un método de pago.")]
    [StringLength(50)]
    public string MetodoPago { get; set; } = "Efectivo";

    [StringLength(100)]
    public string? NumeroReferencia { get; set; }

    [StringLength(250)]
    public string? Observacion { get; set; }
}
