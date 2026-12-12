using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models.ViewModels;
using System.Globalization;

namespace PuntoVenta.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var hoy = DateTime.Today;
        var manana = hoy.AddDays(1);

        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var inicioMesSiguiente = inicioMes.AddMonths(1);

        var model = new DashboardViewModel();

        // ==========================================
        // VENTAS DEL DIA
        // ==========================================

        var ventasHoy = _context.Ventas.Where(v =>
            v.Estado == "Completada" &&
            v.FechaVenta >= hoy &&
            v.FechaVenta < manana);

        model.VentasHoy =
            await ventasHoy.SumAsync(v => (decimal?)v.Total) ?? 0m;

        model.CantidadVentasHoy = await ventasHoy.CountAsync();

        // ==========================================
        // VENTAS DEL MES
        // ==========================================

        var ventasMes = _context.Ventas.Where(v =>
            v.Estado == "Completada" &&
            v.FechaVenta >= inicioMes &&
            v.FechaVenta < inicioMesSiguiente);

        model.VentasMes =
            await ventasMes.SumAsync(v => (decimal?)v.Total) ?? 0m;

        model.CantidadVentasMes = await ventasMes.CountAsync();

        // ==========================================
        // CLIENTES
        // ==========================================

        model.TotalClientes =
            await _context.Clientes.CountAsync(c => c.Activo);

        // ==========================================
        // INVENTARIO
        // ==========================================

        var productosActivos = _context.Productos.Where(p => p.Activo);

        model.TotalProductos = await productosActivos.CountAsync();

        model.TotalUnidadesInventario =
            await productosActivos.SumAsync(p => (int?)p.Stock) ?? 0;

        model.ProductosStockBajo =
            await productosActivos.CountAsync(p => p.Stock <= p.StockMinimo);

        // ==========================================
        // CUENTAS POR COBRAR
        // ==========================================

        var ventasPendientes = await _context.Ventas
            .Include(v => v.Abonos)
            .Where(v =>
                v.Estado == "Completada" &&
                (v.CondicionVenta == "Credito" ||
                 v.CondicionVenta == "Consignacion"))
            .ToListAsync();

        var cuentasConSaldo = ventasPendientes
            .Select(v => new
            {
                Venta = v,
                Saldo = Math.Max(
                    0m,
                    v.Total - v.Abonos.Sum(a => a.Monto))
            })
            .Where(x => x.Saldo > 0)
            .ToList();

        model.TotalCuentasPendientes =
            cuentasConSaldo.Sum(x => x.Saldo);

        model.CantidadCuentasPendientes =
            cuentasConSaldo.Count;

        var cuentasVencidas = cuentasConSaldo
            .Where(x =>
                x.Venta.FechaVencimiento.HasValue &&
                x.Venta.FechaVencimiento.Value.Date < hoy)
            .ToList();

        model.TotalCuentasVencidas =
            cuentasVencidas.Sum(x => x.Saldo);

        model.CantidadCuentasVencidas =
            cuentasVencidas.Count;

        // ==========================================
        // DATOS PARA DONA DE CUENTAS POR COBRAR
        // ==========================================

        var totalVencido = model.TotalCuentasVencidas;

        var totalAlDia = Math.Max(
            0m,
            model.TotalCuentasPendientes - totalVencido);

        model.EstadoCuentas = new List<EstadoCuentaViewModel>
        {
            new()
            {
                Estado = "Al día",
                Total = totalAlDia
            },
            new()
            {
                Estado = "Vencida",
                Total = totalVencido
            }
        };

        // ==========================================
        // ABONOS
        // ==========================================

        model.AbonosHoy = await _context.AbonosVenta
            .Where(a =>
                a.FechaAbono >= hoy &&
                a.FechaAbono < manana)
            .SumAsync(a => (decimal?)a.Monto) ?? 0m;

        model.AbonosMes = await _context.AbonosVenta
            .Where(a =>
                a.FechaAbono >= inicioMes &&
                a.FechaAbono < inicioMesSiguiente)
            .SumAsync(a => (decimal?)a.Monto) ?? 0m;

        // ==========================================
        // GRAFICO DE VENTAS DE LOS ULTIMOS 7 DIAS
        // ==========================================

        var inicioUltimos7Dias = hoy.AddDays(-6);

        var ventasUltimos7Dias = await _context.Ventas
            .Where(v =>
                v.Estado == "Completada" &&
                v.FechaVenta >= inicioUltimos7Dias &&
                v.FechaVenta < manana)
            .Select(v => new
            {
                v.FechaVenta,
                v.Total
            })
            .ToListAsync();

        var cultura = new CultureInfo("es-DO");

        for (int i = 0; i < 7; i++)
        {
            var fecha = inicioUltimos7Dias.AddDays(i);

            var totalDia = ventasUltimos7Dias
                .Where(v => v.FechaVenta.Date == fecha)
                .Sum(v => v.Total);

            model.VentasPorDia.Add(new VentaPorDiaViewModel
            {
                Dia = cultura.TextInfo.ToTitleCase(
                    fecha.ToString("ddd", cultura).Replace(".", "")),
                Total = totalDia
            });
        }

        // ==========================================
        // DONA: VENTAS POR CONDICION DEL MES
        // ==========================================

        var ventasPorCondicion = await _context.Ventas
            .Where(v =>
                v.Estado == "Completada" &&
                v.FechaVenta >= inicioMes &&
                v.FechaVenta < inicioMesSiguiente)
            .Select(v => new
            {
                v.CondicionVenta,
                v.Total
            })
            .ToListAsync();

        model.VentasPorCondicion = ventasPorCondicion
            .GroupBy(v => v.CondicionVenta)
            .Select(g => new DistribucionCondicionViewModel
            {
                Condicion = g.Key,
                Total = g.Sum(v => v.Total)
            })
            .OrderByDescending(x => x.Total)
            .ToList();

        // ==========================================
        // ULTIMAS VENTAS
        // ==========================================

        model.UltimasVentas = await _context.Ventas
            .Include(v => v.Cliente)
            .Where(v => v.Estado == "Completada")
            .OrderByDescending(v => v.FechaVenta)
            .Take(8)
            .ToListAsync();

        // ==========================================
        // PRODUCTOS MAS VENDIDOS
        // ==========================================

        model.ProductosMasVendidos = await _context.DetallesVenta
            .Where(d =>
                d.Venta != null &&
                d.Venta.Estado == "Completada" &&
                d.Producto != null)
            .GroupBy(d => new
            {
                d.ProductoId,
                Nombre = d.Producto!.Nombre,
                Categoria = d.Producto.Categoria
            })
            .Select(g => new ProductoMasVendidoViewModel
            {
                Nombre = g.Key.Nombre,
                Categoria = g.Key.Categoria,
                CantidadVendida = g.Sum(d => d.Cantidad),
                TotalVendido = g.Sum(d => d.Subtotal)
            })
            .OrderByDescending(p => p.CantidadVendida)
            .Take(5)
            .ToListAsync();

        return View(model);
    }
}
