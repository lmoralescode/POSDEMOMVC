
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class DetalleVentas
{
    public int Id { get; set; }

    public int VentaId { get; set; }

    public Ventas? Venta { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un producto.")]
    public int ProductoId { get; set; }

    public Productos? Producto { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    // COSTO DEL PRODUCTO AL MOMENTO DE LA VENTA
    public decimal? CostoUnitario { get; set; }

    public decimal Subtotal { get; set; }
}
