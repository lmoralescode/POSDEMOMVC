
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models.ViewModels;

public class RegistrarAbonoViewModel
{
    public int VentaId { get; set; }

    public string NumeroVenta { get; set; } = string.Empty;

    public string NombreCliente { get; set; } = string.Empty;

    public decimal TotalVenta { get; set; }

    public decimal TotalAbonado { get; set; }

    public decimal SaldoPendiente { get; set; }

    [Required(ErrorMessage = "Debe introducir el monto del abono.")]
    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal Monto { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un método de pago.")]
    public string MetodoPago { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Observacion { get; set; }
}
