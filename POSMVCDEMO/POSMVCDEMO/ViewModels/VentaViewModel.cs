using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.ViewModels;

public class VentaViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un cliente.")]
    public int? ClienteId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un método de pago.")]
    public string MetodoPago { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar una condición.")]
    public string Condicion { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Observacion { get; set; }

    public decimal PorcentajeItbis { get; set; } = 18m;

    public List<DetalleVentaViewModel> Detalles { get; set; }
        = new List<DetalleVentaViewModel>();
}

public class DetalleVentaViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un producto.")]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; } = 1;
}