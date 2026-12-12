
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models
{
    public class Usuario : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;

        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}
