using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;

namespace PuntoVenta.Controllers;

[Authorize(Roles = "Administrador")]
public class CuentasPorPagarController : Controller
{
    private readonly ApplicationDbContext _context;

    public CuentasPorPagarController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE CUENTAS POR PAGAR
    public async Task<IActionResult> Index(string? buscar, string? estado)
    {
        var consulta = _context.CuentasPorPagar
            .AsNoTracking()
            .Include(c => c.Compra)
            .Include(c => c.Proveedor)
            .Include(c => c.Abonos)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(c =>
                c.Proveedor!.Nombre.Contains(buscar) ||
                c.Compra!.NumeroCompra.Contains(buscar));
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            consulta = consulta.Where(c => c.Estado == estado);
        }

        var cuentas = await consulta
            .OrderBy(c => c.FechaVencimiento)
            .ToListAsync();

        ViewBag.Buscar = buscar;
        ViewBag.Estado = estado;

        return View(cuentas);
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

    // REGISTRAR ABONO - MOSTRAR FORMULARIO
    public async Task<IActionResult> RegistrarAbono(int id)
    {
        var cuenta = await _context.CuentasPorPagar
            .Include(c => c.Proveedor)
            .Include(c => c.Compra)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cuenta == null)
        {
            return NotFound();
        }

        if (cuenta.SaldoPendiente <= 0)
        {
            TempData["Mensaje"] = "Esta cuenta ya está pagada.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        ViewBag.Cuenta = cuenta;

        var abono = new AbonoCuentaPorPagar
        {
            CuentaPorPagarId = cuenta.Id,
            FechaPago = DateTime.Today,
            MetodoPago = "Efectivo"
        };

        return View(abono);
    }

    // REGISTRAR ABONO - GUARDAR
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarAbono(
        int id,
        AbonoCuentaPorPagar model)
    {
        // MÉTODOS DE PAGO PERMITIDOS
        string[] metodosPermitidos =
        {
            "Efectivo",
            "Transferencia",
            "Cheque",
            "Tarjeta",
            "Depósito"
        };

        model.MetodoPago = model.MetodoPago?.Trim() ?? "";

        if (!metodosPermitidos.Contains(
            model.MetodoPago,
            StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                nameof(model.MetodoPago),
                "Seleccione un método de pago válido.");
        }

        if (model.FechaPago == default)
        {
            ModelState.AddModelError(
                nameof(model.FechaPago),
                "Debe indicar una fecha de pago válida.");
        }

        if (!ModelState.IsValid)
        {
            var cuentaFormulario = await _context.CuentasPorPagar
                .Include(c => c.Proveedor)
                .Include(c => c.Compra)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cuentaFormulario == null)
            {
                return NotFound();
            }

            ViewBag.Cuenta = cuentaFormulario;
            return View(model);
        }

        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        CuentaPorPagar? cuenta = null;
        decimal saldoAnterior = 0m;
        string? estadoAnterior = null;

        try
        {
            // CONSULTAR NUEVAMENTE EL SALDO REAL
            cuenta = await _context.CuentasPorPagar
                .Include(c => c.Proveedor)
                .Include(c => c.Compra)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cuenta == null)
            {
                await transaccion.RollbackAsync();
                return NotFound();
            }

            if (cuenta.SaldoPendiente <= 0)
            {
                await transaccion.RollbackAsync();

                TempData["Mensaje"] = "Esta cuenta ya está pagada.";

                return RedirectToAction(nameof(Detalle), new { id });
            }

            // VALIDAR QUE EL ABONO NO SUPERE LA DEUDA
            if (model.Monto > cuenta.SaldoPendiente)
            {
                ModelState.AddModelError(
                    nameof(model.Monto),
                    $"El abono no puede superar el saldo pendiente de RD$ {cuenta.SaldoPendiente:N2}.");

                await transaccion.RollbackAsync();

                ViewBag.Cuenta = cuenta;
                return View(model);
            }

            saldoAnterior = cuenta.SaldoPendiente;
            estadoAnterior = cuenta.Estado;

            // CALCULAR NUEVO SALDO
            decimal nuevoSaldo = saldoAnterior - model.Monto;

            cuenta.SaldoPendiente = nuevoSaldo;

            cuenta.Estado = nuevoSaldo <= 0
                ? "Pagada"
                : cuenta.FechaVencimiento.Date < DateTime.Today
                    ? "Vencida"
                    : "Pendiente";

            // EVITAR RECIBIR UNA RELACIÓN DESDE EL FORMULARIO
            model.CuentaPorPagarId = cuenta.Id;
            model.CuentaPorPagar = null;

            _context.AbonosCuentasPorPagar.Add(model);

            await _context.SaveChangesAsync();

            await transaccion.CommitAsync();

            TempData["Mensaje"] =
                "Abono registrado correctamente.";

            return RedirectToAction(nameof(Detalle), new { id });
        }
        catch
        {
            await transaccion.RollbackAsync();

            // RESTAURAR LOS VALORES EN MEMORIA SI OCURRE UN ERROR
            if (cuenta != null)
            {
                cuenta.SaldoPendiente = saldoAnterior;
                cuenta.Estado = estadoAnterior ?? cuenta.Estado;
            }

            ModelState.AddModelError(
                string.Empty,
                "Ocurrió un error al registrar el abono. No se guardaron los cambios.");

            if (cuenta != null)
            {
                ViewBag.Cuenta = cuenta;
            }
            else
            {
                ViewBag.Cuenta = await _context.CuentasPorPagar
                    .Include(c => c.Proveedor)
                    .Include(c => c.Compra)
                    .FirstOrDefaultAsync(c => c.Id == id);
            }

            return View(model);
        }
    }
}
