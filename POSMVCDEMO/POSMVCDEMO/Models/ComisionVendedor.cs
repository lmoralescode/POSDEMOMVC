
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class ComisionVendedor
{
    public int Id { get; set; }

    // VENDEDOR QUE GENERÓ LA COMISIÓN
    public int VendedorId { get; set; }

    public Vendedor? Vendedor { get; set; }

    // VENTA RELACIONADA
    public int VentaId { get; set; }

    public Ventas? Venta { get; set; }

    // ABONO QUE GENERÓ LA COMISIÓN
    // Será null cuando se trate de una venta de contado.
    public int? AbonoVentaId { get; set; }

    public AbonoVenta? AbonoVenta { get; set; }

    // FECHA DE GENERACIÓN
    public DateTime FechaGeneracion { get; set; } = DateTime.Now;

    // IMPORTES HISTÓRICOS
    public decimal MontoCobrado { get; set; }

    public decimal MontoSinItbis { get; set; }

    public decimal CostoProporcional { get; set; }

    public decimal GananciaComisionable { get; set; }

    // PORCENTAJE APLICADO EN ESE MOMENTO
    public decimal PorcentajeAplicado { get; set; }

    // COMISIÓN GENERADA
    public decimal MontoComision { get; set; }

    [StringLength(30)]
    public string Estado { get; set; } = "Pendiente";
}
