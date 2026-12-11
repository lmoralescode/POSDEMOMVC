
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;

namespace POSMVCDEMO.Controllers
{
    public class ComisionesController : Controller
    {
        private readonly ApplicationDbContext _context;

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

            // CALCULAR TOTALES
            ViewBag.TotalGenerado = comisiones.Sum(c => c.MontoComision);

            ViewBag.TotalPagado = comisiones
                .Where(c => c.Estado == "Pagada")
                .Sum(c => c.MontoComision);

            ViewBag.TotalPendiente = comisiones
                .Where(c => c.Estado == "Pendiente")
                .Sum(c => c.MontoComision);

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
