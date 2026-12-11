
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Models;

public class DetallePagoComision
{
    public int Id { get; set; }

    // PAGO QUE SE ESTÁ DISTRIBUYENDO
    public int PagoComisionId { get; set; }

    public PagoComision? PagoComision { get; set; }

    // COMISIÓN A LA QUE SE APLICA EL PAGO
    public int ComisionVendedorId { get; set; }

    public ComisionVendedor? ComisionVendedor { get; set; }

    // IMPORTE APLICADO A ESTA COMISIÓN
    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal MontoAplicado { get; set; }
}
