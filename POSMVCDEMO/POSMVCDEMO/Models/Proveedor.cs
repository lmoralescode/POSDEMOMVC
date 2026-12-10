
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class Proveedor
{
    public int Id { get; set; }

    [StringLength(15)]
    public string? CodigoProveedor { get; set; }

    [Required(ErrorMessage = "El nombre del proveedor es obligatorio")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(20)]
    public string? RNC { get; set; }

    [StringLength(100)]
    public string? Contacto { get; set; }

    [Phone(ErrorMessage = "El teléfono no tiene un formato válido")]
    [StringLength(20)]
    public string? Telefono { get; set; }

    [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido")]
    [StringLength(150)]
    public string? Correo { get; set; }

    [StringLength(250)]
    public string? Direccion { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public bool Activo { get; set; } = true;
}
