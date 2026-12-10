
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models.ViewModels;

public class ActualizarVencimientoViewModel
{
    public int VentaId { get; set; }

    public string NumeroVenta { get; set; } = string.Empty;

    public string NombreCliente { get; set; } = string.Empty;

    public DateTime FechaVenta { get; set; }

    [Required(ErrorMessage = "Debe seleccionar una fecha de vencimiento.")]
    [DataType(DataType.Date)]
    public DateTime? FechaVencimiento { get; set; }
}
