
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PuntoVenta.Models;

public class MovimientoInventario
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un producto.")]
    public int ProductoId { get; set; }

    public Productos? Producto { get; set; }

    [Required(ErrorMessage = "El tipo de movimiento es obligatorio.")]
    [StringLength(20)]
    public string Tipo { get; set; } = string.Empty;

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    [StringLength(250)]
    public string? Observacion { get; set; }
}
