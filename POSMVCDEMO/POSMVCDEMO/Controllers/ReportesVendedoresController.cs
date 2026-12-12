using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models.ViewModels;

namespace POSMVCDEMO.Controllers
{
    [Authorize(Roles = "Administrador,Empleado")]
    public class ReportesVendedoresController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportesVendedoresController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // REPORTE GENERAL DE VENDEDORES
        public async Task<IActionResult> Index(
            int? vendedorId,
            DateTime? fechaDesde,
            DateTime? fechaHasta)
        {
            var modelo = new ReporteVendedoresViewModel
            {
                VendedorId = vendedorId,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta
            };

            // VALIDAR RANGO DE FECHAS
            if (fechaDesde.HasValue &&
                fechaHasta.HasValue &&
                fechaDesde.Value.Date > fechaHasta.Value.Date)
            {
                ModelState.AddModelError(
                    "",
                    "La fecha inicial no puede ser posterior a la fecha final.");

                await CargarVendedores();

                return View(modelo);
            }

            // CONSULTAR VENDEDORES
            var vendedores = await _context.Vendedores
                .AsNoTracking()
                .OrderBy(v => v.Nombre)
                .ToListAsync();

            // CONSULTAR VENTAS
            var consultaVentas = _context.Ventas
                .AsNoTracking()
                .Where(v => v.VendedorId.HasValue);

            if (vendedorId.HasValue)
            {
                consultaVentas = consultaVentas.Where(v =>
                    v.VendedorId == vendedorId.Value);
            }

            if (fechaDesde.HasValue)
            {
                consultaVentas = consultaVentas.Where(v =>
                    v.FechaVenta >= fechaDesde.Value.Date);
            }

            if (fechaHasta.HasValue)
            {
                DateTime limiteSuperior =
                    fechaHasta.Value.Date.AddDays(1);

                consultaVentas = consultaVentas.Where(v =>
                    v.FechaVenta < limiteSuperior);
            }

            var ventas = await consultaVentas
                .Select(v => new
                {
                    v.VendedorId,
                    v.Total
                })
                .ToListAsync();

            // CONSULTAR COMISIONES GENERADAS
            var consultaComisiones = _context.ComisionesVendedores
                .AsNoTracking()
                .AsQueryable();

            if (vendedorId.HasValue)
            {
                consultaComisiones = consultaComisiones.Where(c =>
                    c.VendedorId == vendedorId.Value);
            }

            if (fechaDesde.HasValue)
            {
                consultaComisiones = consultaComisiones.Where(c =>
                    c.FechaGeneracion >= fechaDesde.Value.Date);
            }

            if (fechaHasta.HasValue)
            {
                DateTime limiteSuperior =
                    fechaHasta.Value.Date.AddDays(1);

                consultaComisiones = consultaComisiones.Where(c =>
                    c.FechaGeneracion < limiteSuperior);
            }

            var comisiones = await consultaComisiones
                .Select(c => new
                {
                    c.Id,
                    c.VendedorId,
                    c.MontoComision
                })
                .ToListAsync();

            // CONSULTAR PAGOS APLICADOS A LAS COMISIONES
            var idsComisiones = comisiones
                .Select(c => c.Id)
                .ToList();

            var pagosAplicados = await _context.DetallesPagosComisiones
                .AsNoTracking()
                .Where(d => idsComisiones.Contains(
                    d.ComisionVendedorId))
                .GroupBy(d => d.ComisionVendedorId)
                .Select(g => new
                {
                    ComisionId = g.Key,
                    TotalPagado = g.Sum(d => d.MontoAplicado)
                })
                .ToDictionaryAsync(
                    x => x.ComisionId,
                    x => x.TotalPagado);

            // CONSTRUIR RESULTADOS POR VENDEDOR
            foreach (var vendedor in vendedores)
            {
                if (vendedorId.HasValue &&
                    vendedor.Id != vendedorId.Value)
                {
                    continue;
                }

                var ventasVendedor = ventas
                    .Where(v => v.VendedorId == vendedor.Id)
                    .ToList();

                var comisionesVendedor = comisiones
                    .Where(c => c.VendedorId == vendedor.Id)
                    .ToList();

                decimal totalGenerado = comisionesVendedor.Sum(c =>
                    c.MontoComision);

                decimal totalPagado = 0m;

                foreach (var comision in comisionesVendedor)
                {
                    totalPagado += pagosAplicados.GetValueOrDefault(
                        comision.Id, 0m);
                }

                totalPagado = Math.Min(
                    totalPagado,
                    totalGenerado);

                decimal pendiente = Math.Max(
                    0m,
                    totalGenerado - totalPagado);

                var item = new ReporteVendedorItemViewModel
                {
                    VendedorId = vendedor.Id,
                    NombreVendedor = vendedor.Nombre,

                    CantidadVentas = ventasVendedor.Count,

                    TotalVentas = ventasVendedor.Sum(v => v.Total),

                    ComisionesGeneradas = totalGenerado,

                    ComisionesPagadas = totalPagado,

                    ComisionesPendientes = pendiente
                };

                modelo.Vendedores.Add(item);
            }

            // CALCULAR TOTALES GENERALES
            modelo.TotalVentas = modelo.Vendedores.Sum(v =>
                v.CantidadVentas);

            modelo.MontoTotalVentas = modelo.Vendedores.Sum(v =>
                v.TotalVentas);

            modelo.TotalComisionesGeneradas =
                modelo.Vendedores.Sum(v =>
                    v.ComisionesGeneradas);

            modelo.TotalComisionesPagadas =
                modelo.Vendedores.Sum(v =>
                    v.ComisionesPagadas);

            modelo.TotalComisionesPendientes =
                modelo.Vendedores.Sum(v =>
                    v.ComisionesPendientes);

            await CargarVendedores();

            return View(modelo);
        }

        // LISTA DE VENDEDORES PARA EL FILTRO
        private async Task CargarVendedores()
        {
            ViewBag.Vendedores = await _context.Vendedores
                .AsNoTracking()
                .OrderBy(v => v.Nombre)
                .ToListAsync();
        }
    }
}
