
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PuntoVenta.Models.ViewModels;

public class VentaViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un cliente.")]
    public int ClienteId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un método de pago.")]
    public string MetodoPago { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar una condición de venta.")]
    public string CondicionVenta { get; set; } = string.Empty;

    public int? PlazoCreditoDias { get; set; }
    public bool AplicaItbis { get; set; } = true;

    [DataType(DataType.Date)]
    public DateTime? FechaVencimiento { get; set; }

    [StringLength(250)]
    public string? Observacion { get; set; }

    public int? VendedorId { get; set; }

    public List<SelectListItem> Vendedores { get; set; } = new();

    public List<DetalleVentaViewModel> Detalles { get; set; } = new();

    public List<SelectListItem> Clientes { get; set; } = new();

    public List<SelectListItem> ProductosDisponibles { get; set; } = new();
}

public class DetalleVentaViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un producto.")]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal Subtotal { get; set; }
}
