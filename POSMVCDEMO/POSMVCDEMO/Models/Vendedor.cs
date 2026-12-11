
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class Vendedor
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del vendedor es obligatorio.")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Cedula { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [StringLength(200)]
    public string? Direccion { get; set; }

    [Range(0, 100, ErrorMessage = "El porcentaje debe estar entre 0 y 100.")]
    public decimal PorcentajeComision { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    public bool Activo { get; set; } = true;

    public ICollection<Ventas> Ventas { get; set; } = new List<Ventas>();
}
