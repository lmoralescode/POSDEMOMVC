using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.Models.ViewModels;

namespace PuntoVenta.Controllers;

[Authorize(Roles = "Administrador,Empleado")]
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
        // 5. COBROS Y PAGOS DEL PERÍODO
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

        decimal totalCobrado = cobros.Sum(a => a.Monto);
        decimal totalPagado = pagos.Sum(a => a.Monto);

        ViewBag.Cobros = cobros;
        ViewBag.Pagos = pagos;

        ViewBag.TotalCobrado = totalCobrado;
        ViewBag.TotalPagado = totalPagado;

        ViewBag.BalanceMovimientos =
            totalCobrado - totalPagado;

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

        decimal totalPorCobrar =
            cuentasPorCobrar.Sum(c => c.Saldo);

        ViewBag.TotalPorCobrar = totalPorCobrar;

        var cuentasVencidas = cuentasPorCobrar
            .Where(c =>
                c.FechaVencimiento.HasValue &&
                c.FechaVencimiento.Value.Date < DateTime.Today)
            .ToList();

        ViewBag.CuentasVencidas = cuentasVencidas;
        ViewBag.TotalVencido =
            cuentasVencidas.Sum(c => c.Saldo);

        // ==========================================
        // 7. CUENTAS PENDIENTES POR PAGAR
        // ==========================================

        var cuentasPorPagar = await _context.CuentasPorPagar
            .Where(c => c.SaldoPendiente > 0)
            .Include(c => c.Proveedor)
            .OrderBy(c => c.FechaVencimiento)
            .ToListAsync();

        ViewBag.CuentasPorPagar = cuentasPorPagar;

        decimal totalPorPagar =
            cuentasPorPagar.Sum(c => c.SaldoPendiente);

        ViewBag.TotalPorPagar = totalPorPagar;

        var pagosVencidos = cuentasPorPagar
            .Where(c =>
                c.FechaVencimiento.Date < DateTime.Today)
            .ToList();

        ViewBag.PagosVencidos = pagosVencidos;

        ViewBag.TotalPagosVencidos =
            pagosVencidos.Sum(c => c.SaldoPendiente);

        // ==========================================
        // 8. COMPRAS DEL PERÍODO
        // ==========================================

        var compras = await _context.Compras
            .Where(c =>
                c.Estado == "Completada" &&
                c.FechaCompra >= fechaDesde &&
                c.FechaCompra < fechaLimite)
            .ToListAsync();

        decimal totalComprado =
            compras.Sum(c => c.Total);

        // ==========================================
        // 9. INVENTARIO ACTUAL
        // ==========================================

        var productosActivos = await _context.Productos
            .Where(p => p.Activo)
            .ToListAsync();

        int totalProductos = productosActivos.Count;

        int totalUnidadesInventario =
            productosActivos.Sum(p => p.Stock);

        decimal valorInventario =
            productosActivos.Sum(p =>
                p.PrecioCompra * p.Stock);

        int productosStockBajo =
            productosActivos.Count(p =>
                p.Stock > 0 &&
                p.Stock <= p.StockMinimo);

        int productosAgotados =
            productosActivos.Count(p => p.Stock <= 0);

        // ==========================================
        // 10. CLIENTES Y PROVEEDORES ACTIVOS
        // ==========================================

        int totalClientesActivos =
            await _context.Clientes.CountAsync(c => c.Activo);

        int totalProveedoresActivos =
            await _context.Proveedores.CountAsync(p => p.Activo);

        // ==========================================
        // 11. CONSTRUIR PANEL GERENCIAL
        // ==========================================

        var reporteGerencial = new ReporteGerencialViewModel
        {
            FechaDesde = fechaDesde,
            FechaHasta = hasta.Value.Date,

            // Ventas
            CantidadVentas = ventas.Count,
            TotalVendido = ventas.Sum(v => v.Total),
            TotalSinItbis = ventas.Sum(v => v.Subtotal),
            TotalItbis = ventas.Sum(v => v.MontoItbis),

            // Cobros
            TotalCobrado = totalCobrado,

            // Compras
            CantidadCompras = compras.Count,
            TotalComprado = totalComprado,

            // Rentabilidad
            CostoMercanciaVendida = costoProductosVendidos,
            GananciaBruta = gananciaBruta,

            MargenGanancia = ingresosConCostoRegistrado > 0
                ? (gananciaBruta / ingresosConCostoRegistrado) * 100m
                : 0m,

            // Cuentas
            TotalCuentasPorCobrar = totalPorCobrar,
            TotalCuentasPorPagar = totalPorPagar,

            // Inventario
            TotalProductos = totalProductos,
            TotalUnidadesInventario = totalUnidadesInventario,
            ValorInventario = valorInventario,
            ProductosStockBajo = productosStockBajo,
            ProductosAgotados = productosAgotados,

            // Clientes y proveedores
            TotalClientesActivos = totalClientesActivos,
            TotalProveedoresActivos = totalProveedoresActivos
        };

        // Se conserva la vista actual y su modelo.
        // El panel gerencial estará disponible mediante ViewBag.
        ViewBag.ReporteGerencial = reporteGerencial;

        // ==========================================
        // 12. FILTROS DE FECHAS
        // ==========================================

        ViewBag.Desde = fechaDesde.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta.Value.ToString("yyyy-MM-dd");

        return View(ventas);
    }
}
