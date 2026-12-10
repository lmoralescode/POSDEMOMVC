
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class DetalleCompra
{
    public int Id { get; set; }

    public int CompraId { get; set; }

    public Compra? Compra { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un producto")]
    public int ProductoId { get; set; }

    public Productos? Producto { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero")]
    public int Cantidad { get; set; }

    [Range(0.01, 999999999,
        ErrorMessage = "El costo debe ser mayor que cero")]
    public decimal PrecioUnitario { get; set; }

    public decimal Subtotal { get; set; }
}
