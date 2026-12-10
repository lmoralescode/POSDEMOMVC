
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class CuentaPorPagar
{
    public int Id { get; set; }

    public int CompraId { get; set; }

    public Compra? Compra { get; set; }

    public int ProveedorId { get; set; }

    public Proveedor? Proveedor { get; set; }

    public decimal MontoOriginal { get; set; }

    public decimal SaldoPendiente { get; set; }

    public DateTime FechaEmision { get; set; } = DateTime.Today;

    public DateTime FechaVencimiento { get; set; }

    [StringLength(20)]
    public string Estado { get; set; } = "Pendiente";

    public ICollection<AbonoCuentaPorPagar> Abonos { get; set; }
        = new List<AbonoCuentaPorPagar>();
}
