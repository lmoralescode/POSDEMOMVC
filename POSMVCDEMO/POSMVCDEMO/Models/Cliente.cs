
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PuntoVenta.Models;

public class Cliente
{
    public int Id { get; set; }

    [StringLength(15)]
    public string? CodigoCliente { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    [StringLength(100)]
    public string Apellidos { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Cedula { get; set; }

    [StringLength(20)]
    public string? RNC { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [EmailAddress(ErrorMessage = "El correo no es válido")]
    [StringLength(150)]
    public string? Correo { get; set; }

    [StringLength(250)]
    public string? Direccion { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public bool Activo { get; set; } = true;

    [NotMapped]
    public string NombreCompleto => $"{Nombre} {Apellidos}";
}
