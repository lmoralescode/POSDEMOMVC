
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;

namespace PuntoVenta.Controllers;

public class ReportesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // PANTALLA PRINCIPAL DE REPORTES
    public async Task<IActionResult> Index(
        DateTime? desde,
        DateTime? hasta)
    {
        // PERÍODO POR DEFECTO: MES ACTUAL
        desde ??= new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        hasta ??= DateTime.Today;

        if (hasta.Value.Date < desde.Value.Date)
        {
            ModelState.AddModelError(
                "",
                "La fecha final no puede ser anterior a la fecha inicial.");

            hasta = desde;
        }

        DateTime fechaDesde = desde.Value.Date;
        DateTime fechaLimite = hasta.Value.Date.AddDays(1);

        // ==========================================
        // 1. REPORTE GENERAL DE VENTAS
        // ==========================================

        var ventas = await _context.Ventas
            .Where(v =>
                v.Estado == "Completada" &&
                v.FechaVenta >= fechaDesde &&
                v.FechaVenta < fechaLimite)
            .Include(v => v.Cliente)
            .Include(v => v.Detalles)
                .ThenInclude(d => d.Producto)
            .ToListAsync();

        ViewBag.TotalVentas = ventas.Count;
        ViewBag.SubtotalVentas = ventas.Sum(v => v.Subtotal);
        ViewBag.TotalItbis = ventas.Sum(v => v.MontoItbis);
        ViewBag.ImporteVentas = ventas.Sum(v => v.Total);

        ViewBag.VentasPorCondicion = ventas
            .GroupBy(v => v.CondicionVenta)
            .Select(g => new
            {
                Condicion = g.Key,
                Cantidad = g.Count(),
                Total = g.Sum(v => v.Total)
            })
            .OrderByDescending(g => g.Total)
            .ToList();

        ViewBag.VentasPorMetodoPago = ventas
            .GroupBy(v => v.MetodoPago)
            .Select(g => new
            {
                Metodo = g.Key,
                Cantidad = g.Count(),
                Total = g.Sum(v => v.Total)
            })
            .OrderByDescending(g => g.Total)
            .ToList();

        // ==========================================
        // 2. VENTAS POR CLIENTE
        // ==========================================

        ViewBag.VentasPorCliente = ventas
            .GroupBy(v => new
            {
                v.ClienteId,
                Nombre = v.Cliente != null
                    ? v.Cliente.Nombre
                    : "Cliente no disponible"
            })
            .Select(g => new
            {
                Cliente = g.Key.Nombre,
                CantidadVentas = g.Count(),
                Subtotal = g.Sum(v => v.Subtotal),
                Total = g.Sum(v => v.Total)
            })
            .OrderByDescending(g => g.Total)
            .ToList();

        // ==========================================
        // 3. PRODUCTOS MÁS VENDIDOS
        // ==========================================

        var detalles = ventas
            .SelectMany(v => v.Detalles)
            .ToList();

        ViewBag.ProductosVendidos = detalles
            .GroupBy(d => new
            {
                d.ProductoId,
                Nombre = d.Producto != null
                    ? d.Producto.Nombre
                    : "Producto no disponible"
            })
            .Select(g => new
            {
                Producto = g.Key.Nombre,
                Cantidad = g.Sum(d => d.Cantidad),
                Importe = g.Sum(d => d.Subtotal)
            })
            .OrderByDescending(g => g.Cantidad)
            .ToList();

        // ==========================================
        // 4. REPORTE DE RENTABILIDAD
        // ==========================================

        var detallesConCosto = detalles
            .Where(d => d.CostoUnitario.HasValue)
            .ToList();

        decimal ingresosConCostoRegistrado =
            detallesConCosto.Sum(d => d.Subtotal);

        decimal costoProductosVendidos =
            detallesConCosto.Sum(d =>
                d.CostoUnitario!.Value * d.Cantidad);

        decimal gananciaBruta =
            ingresosConCostoRegistrado - costoProductosVendidos;

        ViewBag.IngresosConCostoRegistrado =
            ingresosConCostoRegistrado;

        ViewBag.CostoProductosVendidos =
            costoProductosVendidos;

        ViewBag.GananciaBruta = gananciaBruta;

        ViewBag.DetallesConCosto = detallesConCosto.Count;

        ViewBag.DetallesSinCosto =
            detalles.Count - detallesConCosto.Count;

        // ==========================================
        // 5. COBROS Y PAGOS
        // ==========================================

        var cobros = await _context.AbonosVenta
            .Where(a =>
                a.FechaAbono >= fechaDesde &&
                a.FechaAbono < fechaLimite)
            .Include(a => a.Venta)
                .ThenInclude(v => v!.Cliente)
            .OrderByDescending(a => a.FechaAbono)
            .ToListAsync();

        var pagos = await _context.AbonosCuentasPorPagar
            .Where(a =>
                a.FechaPago >= fechaDesde &&
                a.FechaPago < fechaLimite)
            .Include(a => a.CuentaPorPagar)
                .ThenInclude(cp => cp!.Proveedor)
            .OrderByDescending(a => a.FechaPago)
            .ToListAsync();

        ViewBag.Cobros = cobros;
        ViewBag.Pagos = pagos;

        ViewBag.TotalCobrado = cobros.Sum(a => a.Monto);
        ViewBag.TotalPagado = pagos.Sum(a => a.Monto);

        ViewBag.BalanceMovimientos =
            cobros.Sum(a => a.Monto) -
            pagos.Sum(a => a.Monto);

        // ==========================================
        // 6. CUENTAS PENDIENTES POR COBRAR
        // ==========================================

        var ventasCredito = await _context.Ventas
            .Where(v =>
                v.Estado == "Completada" &&
                (v.CondicionVenta == "Credito" ||
                 v.CondicionVenta == "Consignacion"))
            .Include(v => v.Cliente)
            .Include(v => v.Abonos)
            .OrderBy(v => v.FechaVencimiento)
            .ToListAsync();

        var cuentasPorCobrar = ventasCredito
            .Select(v => new
            {
                VentaId = v.Id,
                NumeroVenta = v.NumeroVenta,
                Cliente = v.Cliente != null
                    ? v.Cliente.Nombre
                    : "Cliente no disponible",
                Condicion = v.CondicionVenta,
                FechaVencimiento = v.FechaVencimiento,
                Total = v.Total,
                Abonado = v.Abonos.Sum(a => a.Monto),
                Saldo = Math.Max(
                    0m,
                    v.Total - v.Abonos.Sum(a => a.Monto))
            })
            .Where(v => v.Saldo > 0)
            .ToList();

        ViewBag.CuentasPorCobrar = cuentasPorCobrar;

        ViewBag.TotalPorCobrar =
            cuentasPorCobrar.Sum(c => c.Saldo);

        ViewBag.CuentasVencidas = cuentasPorCobrar
            .Where(c =>
                c.FechaVencimiento.HasValue &&
                c.FechaVencimiento.Value.Date < DateTime.Today)
            .ToList();

        ViewBag.TotalVencido =
            ((IEnumerable<dynamic>)ViewBag.CuentasVencidas)
            .Sum(c => (decimal)c.Saldo);

        // ==========================================
        // 7. CUENTAS PENDIENTES POR PAGAR
        // ==========================================

        var cuentasPorPagar = await _context.CuentasPorPagar
            .Where(c => c.SaldoPendiente > 0)
            .Include(c => c.Proveedor)
            .OrderBy(c => c.FechaVencimiento)
            .ToListAsync();

        ViewBag.CuentasPorPagar = cuentasPorPagar;

        ViewBag.TotalPorPagar =
            cuentasPorPagar.Sum(c => c.SaldoPendiente);

        ViewBag.PagosVencidos = cuentasPorPagar
            .Where(c =>
                c.FechaVencimiento.Date < DateTime.Today)
            .ToList();

        ViewBag.TotalPagosVencidos =
            cuentasPorPagar
                .Where(c =>
                    c.FechaVencimiento.Date < DateTime.Today)
                .Sum(c => c.SaldoPendiente);

        // ==========================================
        // FILTROS DE FECHAS
        // ==========================================

        ViewBag.Desde = fechaDesde.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta.Value.ToString("yyyy-MM-dd");

        return View(ventas);
    }
}
