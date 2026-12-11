
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class Productos
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del producto es obligatorio")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Descripcion { get; set; }

    [StringLength(50)]
    public string? CodigoBarras { get; set; }

    [Required(ErrorMessage = "La categoría es obligatoria")]
    [StringLength(100)]
    public string Categoria { get; set; } = string.Empty;

    private decimal _precioCompra;

    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "El precio de compra debe ser mayor que cero")]
    public decimal PrecioCompra
    {
        get => _precioCompra;
        set => _precioCompra = Math.Round(
            value, 2, MidpointRounding.AwayFromZero);
    }

    private decimal _precioVenta;

    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "El precio de venta debe ser mayor que cero")]
    public decimal PrecioVenta
    {
        get => _precioVenta;
        set => _precioVenta = Math.Round(
            value, 2, MidpointRounding.AwayFromZero);
    }

    [Range(0, int.MaxValue,
        ErrorMessage = "La existencia no puede ser negativa")]
    public int Stock { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "El stock mínimo no puede ser negativo")]
    public int StockMinimo { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public bool Activo { get; set; } = true;
}
