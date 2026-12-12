using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;

namespace POSMVCDEMO.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class ComisionesController : Controller
    {
        private readonly ApplicationDbContext _context;

        private static readonly string[] MetodosPago =
        {
            "Efectivo",
            "Tarjeta",
            "Transferencia",
            "Cheque"
        };

        public ComisionesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // HISTORIAL DE COMISIONES
        public async Task<IActionResult> Index(
            int? vendedorId,
            string? estado)
        {
            var consulta = _context.ComisionesVendedores
                .AsNoTracking()
                .Include(c => c.Vendedor)
                .Include(c => c.Venta)
                    .ThenInclude(v => v!.Cliente)
                .Include(c => c.AbonoVenta)
                .AsQueryable();

            // FILTRAR POR VENDEDOR
            if (vendedorId.HasValue)
            {
                consulta = consulta.Where(c =>
                    c.VendedorId == vendedorId.Value);
            }

            // FILTRAR POR ESTADO
            if (!string.IsNullOrWhiteSpace(estado) &&
                estado != "Todos")
            {
                consulta = consulta.Where(c =>
                    c.Estado == estado);
            }

            var comisiones = await consulta
                .OrderByDescending(c => c.FechaGeneracion)
                .ToListAsync();

            // OBTENER LOS PAGOS APLICADOS A CADA COMISIÓN
            var idsComisiones = comisiones
                .Select(c => c.Id)
                .ToList();

            var pagosAplicados = new Dictionary<int, decimal>();

            if (idsComisiones.Any())
            {
                pagosAplicados = await _context.DetallesPagosComisiones
                    .AsNoTracking()
                    .Where(d => idsComisiones.Contains(d.ComisionVendedorId))
                    .GroupBy(d => d.ComisionVendedorId)
                    .Select(g => new
                    {
                        ComisionId = g.Key,
                        TotalPagado = g.Sum(d => d.MontoAplicado)
                    })
                    .ToDictionaryAsync(
                        x => x.ComisionId,
                        x => x.TotalPagado);
            }

            // CALCULAR TOTALES REALES
            ViewBag.TotalGenerado = comisiones.Sum(c => c.MontoComision);

            ViewBag.TotalPagado = comisiones.Sum(c =>
                pagosAplicados.GetValueOrDefault(c.Id, 0m));

            ViewBag.TotalPendiente = comisiones.Sum(c =>
                Math.Max(
                    0m,
                    c.MontoComision -
                    pagosAplicados.GetValueOrDefault(c.Id, 0m)));

            // LISTA DE VENDEDORES PARA FILTRAR
            ViewBag.Vendedores = await _context.Vendedores
                .AsNoTracking()
                .OrderBy(v => v.Nombre)
                .ToListAsync();

            ViewBag.VendedorSeleccionado = vendedorId;
            ViewBag.EstadoSeleccionado = estado ?? "Todos";

            return View(comisiones);
        }

        // HISTORIAL DE PAGOS DE COMISIONES
        public async Task<IActionResult> Pagos(int? vendedorId)
        {
            var consulta = _context.PagosComisiones
                .AsNoTracking()
                .Include(p => p.Vendedor)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.ComisionVendedor)
                        .ThenInclude(c => c!.Venta)
                .AsQueryable();

            if (vendedorId.HasValue)
            {
                consulta = consulta.Where(p =>
                    p.VendedorId == vendedorId.Value);
            }

            var pagos = await consulta
                .OrderByDescending(p => p.FechaPago)
                .ToListAsync();

            ViewBag.Vendedores = await _context.Vendedores
                .AsNoTracking()
                .OrderBy(v => v.Nombre)
                .ToListAsync();

            ViewBag.VendedorSeleccionado = vendedorId;
            ViewBag.TotalPagado = pagos.Sum(p => p.Monto);

            return View(pagos);
        }

        // MOSTRAR FORMULARIO PARA REGISTRAR PAGO
        [HttpGet]
        public async Task<IActionResult> RegistrarPago(int vendedorId)
        {
            var vendedor = await _context.Vendedores
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == vendedorId);

            if (vendedor == null)
            {
                return NotFound();
            }

            await PrepararVistaRegistrarPago(vendedorId);

            return View(vendedor);
        }

        // REGISTRAR PAGO TOTAL O PARCIAL DE COMISIONES
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarPago(
            int vendedorId,
            decimal monto,
            string metodoPago,
            string? observacion)
        {
            var vendedor = await _context.Vendedores
                .FirstOrDefaultAsync(v => v.Id == vendedorId);

            if (vendedor == null)
            {
                return NotFound();
            }

            monto = Math.Round(
                monto,
                2,
                MidpointRounding.AwayFromZero);

            if (monto <= 0)
            {
                ModelState.AddModelError(
                    "monto",
                    "El monto debe ser mayor que cero.");
            }

            if (string.IsNullOrWhiteSpace(metodoPago) ||
                !MetodosPago.Contains(metodoPago))
            {
                ModelState.AddModelError(
                    "metodoPago",
                    "Seleccione un método de pago válido.");
            }

            if (!ModelState.IsValid)
            {
                await PrepararVistaRegistrarPago(vendedorId);
                return View("RegistrarPago", vendedor);
            }

            // INICIAR TRANSACCIÓN
            await using var transaccion =
                await _context.Database.BeginTransactionAsync();

            // OBTENER LAS COMISIONES DEL VENDEDOR
            var comisiones = await _context.ComisionesVendedores
                .Where(c => c.VendedorId == vendedorId)
                .OrderBy(c => c.FechaGeneracion)
                .ThenBy(c => c.Id)
                .ToListAsync();

            var idsComisiones = comisiones
                .Select(c => c.Id)
                .ToList();

            var pagosAplicados = new Dictionary<int, decimal>();

            if (idsComisiones.Any())
            {
                pagosAplicados = await _context.DetallesPagosComisiones
                    .Where(d => idsComisiones.Contains(d.ComisionVendedorId))
                    .GroupBy(d => d.ComisionVendedorId)
                    .Select(g => new
                    {
                        ComisionId = g.Key,
                        TotalPagado = g.Sum(d => d.MontoAplicado)
                    })
                    .ToDictionaryAsync(
                        x => x.ComisionId,
                        x => x.TotalPagado);
            }

            // CALCULAR EL SALDO REAL PENDIENTE
            decimal saldoPendiente = comisiones.Sum(c =>
                Math.Max(
                    0m,
                    c.MontoComision -
                    pagosAplicados.GetValueOrDefault(c.Id, 0m)));

            if (monto > saldoPendiente)
            {
                await transaccion.RollbackAsync();

                ModelState.AddModelError(
                    "monto",
                    $"El monto supera el saldo pendiente de RD$ {saldoPendiente:N2}.");

                await PrepararVistaRegistrarPago(vendedorId);

                return View("RegistrarPago", vendedor);
            }

            // GENERAR NÚMERO ÚNICO DE RECIBO
            string numeroRecibo;

            do
            {
                numeroRecibo =
                    $"COM-{DateTime.Now:yyyyMMddHHmmssfff}-" +
                    Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();

            } while (await _context.PagosComisiones
                .AnyAsync(p => p.NumeroRecibo == numeroRecibo));

            // CREAR EL REGISTRO DEL PAGO
            var pago = new PagoComision
            {
                VendedorId = vendedorId,
                FechaPago = DateTime.Now,
                NumeroRecibo = numeroRecibo,
                Monto = monto,
                MetodoPago = metodoPago,
                Observacion = observacion
            };

            _context.PagosComisiones.Add(pago);

            // GUARDAR PARA OBTENER EL ID DEL RECIBO
            await _context.SaveChangesAsync();

            // DISTRIBUIR EL PAGO ENTRE LAS COMISIONES MÁS ANTIGUAS
            decimal montoRestante = monto;

            foreach (var comision in comisiones)
            {
                if (montoRestante <= 0)
                {
                    break;
                }

                decimal yaPagado =
                    pagosAplicados.GetValueOrDefault(comision.Id, 0m);

                decimal pendienteComision =
                    Math.Max(0m, comision.MontoComision - yaPagado);

                if (pendienteComision <= 0)
                {
                    comision.Estado = "Pagada";
                    continue;
                }

                decimal montoAplicado =
                    Math.Min(montoRestante, pendienteComision);

                if (montoAplicado <= 0)
                {
                    continue;
                }

                // DETALLE DEL RECIBO
                var detalle = new DetallePagoComision
                {
                    PagoComisionId = pago.Id,
                    ComisionVendedorId = comision.Id,
                    MontoAplicado = montoAplicado
                };

                _context.DetallesPagosComisiones.Add(detalle);

                // ACTUALIZAR EL SALDO DE ESTA COMISIÓN
                yaPagado += montoAplicado;
                montoRestante -= montoAplicado;

                // SOLO MARCAR PAGADA CUANDO ESTÉ COMPLETAMENTE CUBIERTA
                comision.Estado =
                    yaPagado >= comision.MontoComision
                        ? "Pagada"
                        : "Pendiente";
            }

            // GUARDAR DETALLES Y ESTADOS
            await _context.SaveChangesAsync();

            // CONFIRMAR TRANSACCIÓN
            await transaccion.CommitAsync();

            // IR AL HISTORIAL DE PAGOS
            return RedirectToAction(
                nameof(Pagos),
                new { vendedorId });
        }

        // PREPARAR DATOS DEL FORMULARIO DE PAGO
        private async Task PrepararVistaRegistrarPago(int vendedorId)
        {
            var comisiones = await _context.ComisionesVendedores
                .AsNoTracking()
                .Where(c => c.VendedorId == vendedorId)
                .Select(c => new
                {
                    c.Id,
                    c.MontoComision
                })
                .ToListAsync();

            var idsComisiones = comisiones
                .Select(c => c.Id)
                .ToList();

            decimal totalPagado = 0m;

            if (idsComisiones.Any())
            {
                totalPagado = await _context.DetallesPagosComisiones
                    .AsNoTracking()
                    .Where(d => idsComisiones.Contains(d.ComisionVendedorId))
                    .SumAsync(d => (decimal?)d.MontoAplicado) ?? 0m;
            }

            decimal totalGenerado = comisiones.Sum(c => c.MontoComision);

            ViewBag.SaldoPendiente = Math.Max(
                0m,
                totalGenerado - totalPagado);

            ViewBag.MetodosPago = MetodosPago;
        }

        // VER RECIBO DE PAGO DE COMISIÓN
        public async Task<IActionResult> Recibo(int id)
        {
            var pago = await _context.PagosComisiones
                .AsNoTracking()
                .Include(p => p.Vendedor)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.ComisionVendedor)
                        .ThenInclude(c => c!.Venta)
                            .ThenInclude(v => v!.Cliente)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pago == null)
            {
                return NotFound();
            }

            return View(pago);
        }
    }
}
