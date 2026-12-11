
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class PagoComision
{
    public int Id { get; set; }

    // VENDEDOR QUE RECIBE EL PAGO
    public int VendedorId { get; set; }

    public Vendedor? Vendedor { get; set; }

    // INFORMACIÓN DEL PAGO
    public DateTime FechaPago { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "El número de recibo es obligatorio.")]
    [StringLength(30)]
    public string NumeroRecibo { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal Monto { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un método de pago.")]
    [StringLength(30)]
    public string MetodoPago { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Observacion { get; set; }

    public ICollection<DetallePagoComision> Detalles { get; set; }
    = new List<DetallePagoComision>();
}
