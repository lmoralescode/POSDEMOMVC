
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize]
public class VencimientosController : Controller
{
    private readonly ApplicationDbContext _context;

    public VencimientosController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE VENCIMIENTOS
    public async Task<IActionResult> Index(
        string? buscar,
        string? condicion,
        string? estado,
        DateTime? desde,
        DateTime? hasta)
    {
        condicion = string.IsNullOrWhiteSpace(condicion)
            ? "Todas"
            : condicion;

        estado = string.IsNullOrWhiteSpace(estado)
            ? "Todos"
            : estado;

        var hoy = DateTime.Today;

        // RECUPERAR FECHAS DE VENTAS ANTIGUAS A CRÉDITO
        var ventasCreditoSinFecha = await _context.Ventas
            .Where(v =>
                v.CondicionVenta == "Credito" &&
                v.FechaVencimiento == null &&
                (v.PlazoCreditoDias == 30 ||
                 v.PlazoCreditoDias == 45 ||
                 v.PlazoCreditoDias == 60))
            .ToListAsync();

        foreach (var venta in ventasCreditoSinFecha)
        {
            venta.FechaVencimiento = venta.FechaVenta.Date.AddDays(
                venta.PlazoCreditoDias!.Value
            );
        }

        if (ventasCreditoSinFecha.Any())
        {
            await _context.SaveChangesAsync();
        }

        // CONSULTA DE VENCIMIENTOS
        var consulta = _context.Ventas
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Abonos)
            .Where(v =>
                (v.CondicionVenta == "Credito" ||
                 v.CondicionVenta == "Consignacion") &&
                v.FechaVencimiento != null)
            .AsQueryable();

        // BUSCAR POR CONDUCE O CLIENTE
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(v =>
                v.NumeroVenta.Contains(buscar) ||
                (v.Cliente != null &&
                 (v.Cliente.Nombre.Contains(buscar) ||
                  v.Cliente.Apellidos.Contains(buscar))));
        }

        // FILTRAR POR CONDICIÓN
        if (condicion == "Credito" ||
            condicion == "Consignacion")
        {
            consulta = consulta.Where(v =>
                v.CondicionVenta == condicion);
        }

        // FILTRAR DESDE LA FECHA DE VENTA
        if (desde.HasValue)
        {
            consulta = consulta.Where(v =>
                v.FechaVenta >= desde.Value.Date);
        }

        // FILTRAR HASTA LA FECHA DE VENTA
        if (hasta.HasValue)
        {
            var fechaLimite = hasta.Value.Date.AddDays(1);

            consulta = consulta.Where(v =>
                v.FechaVenta < fechaLimite);
        }

        var ventas = await consulta
            .OrderBy(v => v.FechaVencimiento)
            .ToListAsync();

        var vencimientos = ventas.Select(v =>
        {
            decimal abonado = v.Abonos.Sum(a => a.Monto);
            decimal saldo = Math.Max(0m, v.Total - abonado);

            string estadoCuenta;
            int? diasRestantes = null;

            if (saldo <= 0)
            {
                estadoCuenta = "Pagada";
            }
            else
            {
                diasRestantes =
                    (v.FechaVencimiento!.Value.Date - hoy).Days;

                if (diasRestantes < 0)
                {
                    estadoCuenta = "Vencida";
                }
                else if (diasRestantes <= 7)
                {
                    estadoCuenta = "Próxima a vencer";
                }
                else
                {
                    estadoCuenta = "Pendiente";
                }
            }

            return new VencimientoItemViewModel
            {
                VentaId = v.Id,
                NumeroVenta = v.NumeroVenta,
                NombreCliente = v.Cliente?.NombreCompleto ?? "Cliente",
                FechaVenta = v.FechaVenta,
                FechaVencimiento = v.FechaVencimiento,
                CondicionVenta = v.CondicionVenta,
                TotalVenta = v.Total,
                TotalAbonado = abonado,
                SaldoPendiente = saldo,
                Estado = estadoCuenta,
                DiasRestantes = diasRestantes
            };
        }).ToList();

        // FILTRAR POR ESTADO
        if (estado != "Todos")
        {
            vencimientos = vencimientos
                .Where(v => v.Estado == estado)
                .ToList();
        }

        // BUSCAR CONSIGNACIONES SIN FECHA DE VENCIMIENTO
        var consignacionesSinFecha = new List<ActualizarVencimientoViewModel>();

        if (condicion != "Credito")
        {
            var consultaConsignaciones = _context.Ventas
                .AsNoTracking()
                .Include(v => v.Cliente)
                .Include(v => v.Abonos)
                .Where(v =>
                    v.CondicionVenta == "Consignacion" &&
                    v.FechaVencimiento == null)
                .AsQueryable();

            // APLICAR BÚSQUEDA
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                consultaConsignaciones = consultaConsignaciones.Where(v =>
                    v.NumeroVenta.Contains(buscar) ||
                    (v.Cliente != null &&
                     (v.Cliente.Nombre.Contains(buscar) ||
                      v.Cliente.Apellidos.Contains(buscar))));
            }

            // APLICAR FECHA DESDE
            if (desde.HasValue)
            {
                consultaConsignaciones = consultaConsignaciones.Where(v =>
                    v.FechaVenta >= desde.Value.Date);
            }

            // APLICAR FECHA HASTA
            if (hasta.HasValue)
            {
                var fechaLimiteConsignacion = hasta.Value.Date.AddDays(1);

                consultaConsignaciones = consultaConsignaciones.Where(v =>
                    v.FechaVenta < fechaLimiteConsignacion);
            }

            var ventasSinFecha = await consultaConsignaciones.ToListAsync();

            consignacionesSinFecha = ventasSinFecha
                .Where(v => v.Total - v.Abonos.Sum(a => a.Monto) > 0)
                .Select(v => new ActualizarVencimientoViewModel
                {
                    VentaId = v.Id,
                    NumeroVenta = v.NumeroVenta,
                    NombreCliente = v.Cliente?.NombreCompleto ?? "Cliente",
                    FechaVenta = v.FechaVenta,
                    FechaVencimiento = null
                })
                .ToList();
        }

        var model = new VencimientoViewModel
        {
            Buscar = buscar,
            Condicion = condicion,
            Estado = estado,
            Desde = desde,
            Hasta = hasta,

            Vencimientos = vencimientos,
            ConsignacionesSinFecha = consignacionesSinFecha,

            TotalPendiente = vencimientos
                .Where(v => v.SaldoPendiente > 0)
                .Sum(v => v.SaldoPendiente),

            TotalVencido = vencimientos
                .Where(v => v.Estado == "Vencida")
                .Sum(v => v.SaldoPendiente),

            TotalProximoVencer = vencimientos
                .Where(v => v.Estado == "Próxima a vencer")
                .Sum(v => v.SaldoPendiente),

            CantidadVencidas = vencimientos
                .Count(v => v.Estado == "Vencida"),

            CantidadProximas = vencimientos
                .Count(v => v.Estado == "Próxima a vencer"),

            CantidadPagadas = vencimientos
                .Count(v => v.Estado == "Pagada")
        };

        return View(model);
    }

    // MOSTRAR FORMULARIO PARA ACTUALIZAR VENCIMIENTO
    [HttpGet]
    public async Task<IActionResult> Actualizar(int id)
    {
        var venta = await _context.Ventas
            .Include(v => v.Cliente)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null)
        {
            return NotFound();
        }

        if (venta.CondicionVenta != "Credito" &&
            venta.CondicionVenta != "Consignacion")
        {
            return BadRequest("Esta venta no requiere fecha de vencimiento.");
        }

        var model = new ActualizarVencimientoViewModel
        {
            VentaId = venta.Id,
            NumeroVenta = venta.NumeroVenta,
            NombreCliente = venta.Cliente?.NombreCompleto ?? "Cliente",
            FechaVenta = venta.FechaVenta,
            FechaVencimiento = venta.FechaVencimiento
        };

        return View(model);
    }

    // GUARDAR FECHA DE VENCIMIENTO
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Actualizar(
        ActualizarVencimientoViewModel model)
    {
        var venta = await _context.Ventas
            .FirstOrDefaultAsync(v => v.Id == model.VentaId);

        if (venta == null)
        {
            return NotFound();
        }

        if (venta.CondicionVenta != "Credito" &&
            venta.CondicionVenta != "Consignacion")
        {
            return BadRequest("Esta venta no requiere fecha de vencimiento.");
        }

        if (model.FechaVencimiento.HasValue &&
            model.FechaVencimiento.Value.Date < venta.FechaVenta.Date)
        {
            ModelState.AddModelError(
                nameof(model.FechaVencimiento),
                "La fecha de vencimiento no puede ser anterior a la fecha de venta."
            );
        }

        if (!ModelState.IsValid)
        {
            var cliente = await _context.Ventas
                .Where(v => v.Id == model.VentaId)
                .Select(v => v.Cliente != null
                    ? v.Cliente.NombreCompleto
                    : "Cliente")
                .FirstOrDefaultAsync();

            model.NumeroVenta = venta.NumeroVenta;
            model.NombreCliente = cliente ?? "Cliente";
            model.FechaVenta = venta.FechaVenta;

            return View(model);
        }

        venta.FechaVencimiento = model.FechaVencimiento!.Value.Date;

        await _context.SaveChangesAsync();

        TempData["MensajeExito"] =
            "La fecha de vencimiento se actualizó correctamente.";

        return RedirectToAction(nameof(Index));
    }
}
