
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models.ViewModels;

public class CompraViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un proveedor.")]
    public int ProveedorId { get; set; }

    [Required(ErrorMessage = "El número de compra es obligatorio.")]
    public string NumeroCompra { get; set; } = string.Empty;

    public string? NumeroDocumento { get; set; }

    [Required(ErrorMessage = "La fecha de compra es obligatoria.")]
    public DateTime FechaCompra { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Debe seleccionar una condición de pago.")]
    public string CondicionPago { get; set; } = "Contado";

    public DateTime? FechaVencimiento { get; set; }

    [Range(0, 100, ErrorMessage = "El ITBIS debe estar entre 0 y 100.")]
    public decimal PorcentajeItbis { get; set; } = 18m;
    public bool AplicaItbis { get; set; } = true;

    public string? Observacion { get; set; }

    public List<DetalleCompraViewModel> Detalles { get; set; }
        = new();
}

public class DetalleCompraViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un producto.")]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; }

    [Range(0.01, 999999999,
        ErrorMessage = "El costo debe ser mayor que cero.")]
    public decimal PrecioUnitario { get; set; }
}
