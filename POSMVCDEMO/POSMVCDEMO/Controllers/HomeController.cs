
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using POSMVCDEMO.Models;
using System.Diagnostics;

namespace POSMVCDEMO.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // ESTADÍSTICAS DE CLIENTES
            ViewBag.TotalClientes = await _context.Clientes.CountAsync();

            // ESTADÍSTICAS DE PRODUCTOS ACTIVOS
            var productos = _context.Productos
                .Where(p => p.Activo);

            ViewBag.TotalProductos = await productos.CountAsync();

            // PRODUCTOS DISPONIBLES
            ViewBag.ProductosDisponibles = await productos
                .CountAsync(p => p.Stock > p.StockMinimo);

            // PRODUCTOS CON STOCK BAJO
            ViewBag.ProductosStockBajo = await productos
                .CountAsync(p => p.Stock > 0 &&
                                 p.Stock <= p.StockMinimo);

            // PRODUCTOS AGOTADOS
            ViewBag.ProductosAgotados = await productos
                .CountAsync(p => p.Stock == 0);

            // MOVIMIENTOS DE INVENTARIO
            ViewBag.TotalMovimientos = await
                _context.MovimientosInventario.CountAsync();

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ??
                            HttpContext.TraceIdentifier
            });
        }
    }
}
