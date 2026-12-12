
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize]
public class CuentasPorCobrarController : Controller
{
    private readonly ApplicationDbContext _context;

    public CuentasPorCobrarController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE CUENTAS POR COBRAR
    public async Task<IActionResult> Index(
        string? buscar,
        string? condicion,
        DateTime? desde,
        DateTime? hasta)
    {
        condicion = string.IsNullOrWhiteSpace(condicion)
            ? "Todas"
            : condicion;

        var consulta = _context.Ventas
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Abonos)
            .Where(v =>
                v.CondicionVenta == "Credito" ||
                v.CondicionVenta == "Consignacion")
            .AsQueryable();

        // BUSCAR POR CONDUCE O CLIENTE
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(v =>
                v.NumeroVenta.Contains(buscar) ||
                v.Cliente!.Nombre.Contains(buscar) ||
                v.Cliente.Apellidos.Contains(buscar));
        }

        // FILTRAR POR CONDICIÓN
        if (condicion == "Credito" || condicion == "Consignacion")
        {
            consulta = consulta.Where(v =>
                v.CondicionVenta == condicion);
        }

        // FILTRAR DESDE
        if (desde.HasValue)
        {
            consulta = consulta.Where(v =>
                v.FechaVenta >= desde.Value.Date);
        }

        // FILTRAR HASTA
        if (hasta.HasValue)
        {
            var fechaLimite = hasta.Value.Date.AddDays(1);

            consulta = consulta.Where(v =>
                v.FechaVenta < fechaLimite);
        }

        var ventas = await consulta
            .OrderByDescending(v => v.FechaVenta)
            .ToListAsync();


        var cuentas = ventas.Select(v =>
        {
            decimal abonado = v.Abonos
                .Where(a => a.TipoMovimiento == "Abono")
                .Sum(a => a.Monto);

            decimal pagado = v.Abonos
                .Where(a => a.TipoMovimiento == "Pago")
                .Sum(a => a.Monto);

            decimal totalRecibido = abonado + pagado;

            decimal saldo = Math.Max(0m, v.Total - totalRecibido);

            return new CuentaPorCobrarItemViewModel
            {
                VentaId = v.Id,
                NumeroVenta = v.NumeroVenta,
                NombreCliente = v.Cliente?.NombreCompleto ?? "Cliente",
                FechaVenta = v.FechaVenta,
                CondicionVenta = v.CondicionVenta,
                TotalVenta = v.Total,
                TotalAbonado = abonado,
                TotalPagado = pagado,
                SaldoPendiente = saldo,

                EstadoCuenta = saldo <= 0
                    ? "Pagado"
                    : totalRecibido > 0
                        ? "Parcial"
                        : "Pendiente"
            };
        }).ToList();

        var model = new CuentaPorCobrarViewModel
        {
            Buscar = buscar,
            Condicion = condicion,
            Desde = desde,
            Hasta = hasta,

            Cuentas = cuentas,

            TotalPendiente = cuentas.Sum(c => c.SaldoPendiente),

            TotalCredito = cuentas
                .Where(c => c.CondicionVenta == "Credito")
                .Sum(c => c.SaldoPendiente),

            TotalConsignacion = cuentas
                .Where(c => c.CondicionVenta == "Consignacion")
                .Sum(c => c.SaldoPendiente),

            CantidadCuentas = cuentas.Count(c => c.SaldoPendiente > 0)
        };

        return View(model);
    }


    // DETALLE DE UNA CUENTA
    public async Task<IActionResult> Details(int id)
    {
        var venta = await _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Abonos.OrderByDescending(a => a.FechaAbono))
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null ||
            (venta.CondicionVenta != "Credito" &&
             venta.CondicionVenta != "Consignacion"))
        {
            return NotFound();
        }

        // SEPARAR LOS ABONOS PARCIALES DE LOS PAGOS FINALES
        decimal totalAbonado = venta.Abonos
            .Where(a => a.TipoMovimiento == "Abono")
            .Sum(a => a.Monto);

        decimal totalPagado = venta.Abonos
            .Where(a => a.TipoMovimiento == "Pago")
            .Sum(a => a.Monto);

        // TOTAL RECIBIDO POR ESTA VENTA
        decimal totalRecibido = totalAbonado + totalPagado;

        // SALDO PENDIENTE
        decimal saldoPendiente = Math.Max(
            0m,
            venta.Total - totalRecibido);

        // INFORMACIÓN PARA LA VISTA
        ViewBag.TotalAbonado = totalAbonado;
        ViewBag.TotalPagado = totalPagado;
        ViewBag.TotalRecibido = totalRecibido;
        ViewBag.SaldoPendiente = saldoPendiente;

        return View(venta);
    }


    // FORMULARIO PARA REGISTRAR UN ABONO
    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> RegistrarAbono(int id)
    {
        var venta = await _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Abonos)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null ||
            (venta.CondicionVenta != "Credito" &&
             venta.CondicionVenta != "Consignacion"))
        {
            return NotFound();
        }

        var totalAbonado = venta.Abonos.Sum(a => a.Monto);
        var saldo = Math.Max(0m, venta.Total - totalAbonado);

        if (saldo <= 0)
        {
            TempData["MensajeExito"] = "Esta cuenta ya está pagada.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new RegistrarAbonoViewModel
        {
            VentaId = venta.Id,
            NumeroVenta = venta.NumeroVenta,
            NombreCliente = venta.Cliente?.NombreCompleto ?? "Cliente",
            TotalVenta = venta.Total,
            TotalAbonado = totalAbonado,
            SaldoPendiente = saldo,
            MetodoPago = "Efectivo"
        };

        return View(model);
    }

    // GUARDAR ABONO
    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarAbono(
        RegistrarAbonoViewModel model)
    {
        var venta = await _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Abonos)
            .Include(v => v.Detalles)
            .FirstOrDefaultAsync(v => v.Id == model.VentaId);

        if (venta == null ||
            (venta.CondicionVenta != "Credito" &&
             venta.CondicionVenta != "Consignacion"))
        {
            return NotFound();
        }

        decimal totalAbonado = venta.Abonos.Sum(a => a.Monto);
        decimal saldoPendiente = Math.Max(0m, venta.Total - totalAbonado);

        // VALIDAR MÉTODO DE PAGO
        string[] metodosPermitidos =
        {
            "Efectivo",
            "Tarjeta",
            "Transferencia",
            "Cheque"
        };

        if (!metodosPermitidos.Contains(model.MetodoPago))
        {
            ModelState.AddModelError(
                nameof(model.MetodoPago),
                "Seleccione un método de pago válido.");
        }

        // VALIDAR QUE EL ABONO NO SUPERE EL SALDO
        if (model.Monto > saldoPendiente)
        {
            ModelState.AddModelError(
                nameof(model.Monto),
                $"El abono no puede superar el saldo pendiente de RD$ {saldoPendiente:N2}.");
        }

        if (saldoPendiente <= 0)
        {
            TempData["MensajeExito"] = "Esta cuenta ya está pagada.";
            return RedirectToAction(nameof(Details),
                new { id = venta.Id });
        }

        if (!ModelState.IsValid)
        {
            model.NumeroVenta = venta.NumeroVenta;
            model.NombreCliente = venta.Cliente?.NombreCompleto ?? "Cliente";
            model.TotalVenta = venta.Total;
            model.TotalAbonado = totalAbonado;
            model.SaldoPendiente = saldoPendiente;

            return View(model);
        }

        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {

            // DETERMINAR SI ES UN ABONO PARCIAL O UN PAGO FINAL
            bool esPagoCompleto = model.Monto == saldoPendiente;

            // CREAR EL REGISTRO DEL MOVIMIENTO
            var abono = new AbonoVenta
            {
                VentaId = venta.Id,
                FechaAbono = DateTime.Now,

                NumeroRecibo =
                    $"REC-{DateTime.Now:yyyyMMddHHmmss}-" +
                    Guid.NewGuid().ToString("N")[..4].ToUpper(),

                Monto = model.Monto,

                TipoMovimiento = esPagoCompleto
                    ? "Pago"
                    : "Abono",

                MetodoPago = model.MetodoPago,
                Observacion = model.Observacion?.Trim()
            };


            _context.AbonosVenta.Add(abono);

            // GUARDAR EL ABONO
            await _context.SaveChangesAsync();

            // GENERAR COMISIÓN PARA EL VENDEDOR
            if (venta.VendedorId.HasValue)
            {
                // BUSCAR EL VENDEDOR, INCLUSO SI FUE DESACTIVADO
                var vendedor = await _context.Vendedores
                    .FirstOrDefaultAsync(v =>
                        v.Id == venta.VendedorId.Value);

                if (vendedor != null &&
                    vendedor.PorcentajeComision > 0)
                {
                    // COSTO HISTÓRICO TOTAL DE LOS PRODUCTOS
                    decimal costoTotal = venta.Detalles.Sum(d =>
                        d.Cantidad * (d.CostoUnitario ?? 0m));

                    // COMPROBAR SI TODOS LOS ABONOS ANTERIORES
                    // TIENEN SU COMISIÓN REGISTRADA.
                    int comisionesAnteriores = await _context.ComisionesVendedores
                        .CountAsync(c =>
                            c.VentaId == venta.Id &&
                            c.AbonoVentaId != null);

                    bool abonosAnterioresComisionados =
                        comisionesAnteriores == venta.Abonos.Count;

                    // DETERMINAR SI ESTE ABONO LIQUIDA LA VENTA
                    bool esUltimoAbono =
                        totalAbonado + abono.Monto >= venta.Total;

                    decimal montoSinItbis;
                    decimal costoProporcional;

                    if (esUltimoAbono && abonosAnterioresComisionados)
                    {
                        // UTILIZAR EL SALDO EXACTO PARA EVITAR
                        // DIFERENCIAS DE REDONDEO.
                        var comisionesPrevias = await _context.ComisionesVendedores
                            .Where(c =>
                                c.VentaId == venta.Id &&
                                c.AbonoVentaId != null)
                            .ToListAsync();

                        montoSinItbis = Math.Round(
                            venta.Subtotal -
                            comisionesPrevias.Sum(c => c.MontoSinItbis), 2);

                        costoProporcional = Math.Round(
                            costoTotal -
                            comisionesPrevias.Sum(c => c.CostoProporcional), 2);
                    }
                    else
                    {
                        // DISTRIBUIR PROPORCIONALMENTE EL ABONO
                        decimal proporcion = abono.Monto / venta.Total;

                        montoSinItbis = Math.Round(
                            venta.Subtotal * proporcion, 2);

                        costoProporcional = Math.Round(
                            costoTotal * proporcion, 2);
                    }

                    // CALCULAR GANANCIA COMISIONABLE
                    decimal gananciaComisionable = Math.Round(
                        montoSinItbis - costoProporcional, 2);

                    // GENERAR COMISIÓN SOLAMENTE SI HAY GANANCIA
                    if (gananciaComisionable > 0)
                    {
                        decimal montoComision = Math.Round(
                            gananciaComisionable *
                            vendedor.PorcentajeComision / 100m, 2);

                        var comision = new ComisionVendedor
                        {
                            VendedorId = vendedor.Id,
                            VentaId = venta.Id,
                            AbonoVentaId = abono.Id,

                            FechaGeneracion = DateTime.Now,

                            MontoCobrado = abono.Monto,
                            MontoSinItbis = montoSinItbis,
                            CostoProporcional = costoProporcional,
                            GananciaComisionable = gananciaComisionable,

                            PorcentajeAplicado = vendedor.PorcentajeComision,
                            MontoComision = montoComision,

                            Estado = "Pendiente"
                        };

                        _context.ComisionesVendedores.Add(comision);

                        await _context.SaveChangesAsync();
                    }
                }
            }

            // CONFIRMAR ABONO Y COMISIÓN EN LA MISMA TRANSACCIÓN
            await transaccion.CommitAsync();

            TempData["MensajeExito"] = esPagoCompleto
                ? "El pago se registró correctamente."
                : "El abono se registró correctamente.";

            return RedirectToAction(
                nameof(Details),
                new { id = venta.Id });
        }
        catch
        {
            await transaccion.RollbackAsync();

            ModelState.AddModelError(
                "",
                "No fue posible registrar el abono. No se guardaron los cambios.");

            model.NumeroVenta = venta.NumeroVenta;
            model.NombreCliente = venta.Cliente?.NombreCompleto ?? "Cliente";
            model.TotalVenta = venta.Total;
            model.TotalAbonado = totalAbonado;
            model.SaldoPendiente = saldoPendiente;

            return View(model);
        }
    }


    // DETALLE DE UNA CUENTA POR PAGAR
    public async Task<IActionResult> Detalle(int id)
    {
        var cuenta = await _context.CuentasPorPagar
            .AsNoTracking()
            .Include(c => c.Compra)
            .Include(c => c.Proveedor)
            .Include(c => c.Abonos)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cuenta == null)
        {
            return NotFound();
        }

        return View(cuenta);
    }

}
