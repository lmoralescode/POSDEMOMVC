
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;

namespace PuntoVenta.Controllers;

public class MovimientosInventarioController : Controller
{
    private readonly ApplicationDbContext _context;

    public MovimientosInventarioController(ApplicationDbContext context)
    {
        _context = context;
    }

    // HISTORIAL DE MOVIMIENTOS
    public async Task<IActionResult> Index(string buscar, string tipo)
    {
        var movimientos = _context.MovimientosInventario
            .Include(m => m.Producto)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            movimientos = movimientos.Where(m =>
                m.Producto != null &&
                m.Producto.Nombre.Contains(buscar));
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            movimientos = movimientos.Where(m => m.Tipo == tipo);
        }

        ViewBag.Buscar = buscar;
        ViewBag.Tipo = tipo;

        return View(await movimientos
            .OrderByDescending(m => m.Fecha)
            .ToListAsync());
    }

    // DETALLES DEL MOVIMIENTO
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var movimiento = await _context.MovimientosInventario
            .Include(m => m.Producto)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movimiento == null)
            return NotFound();

        return View(movimiento);
    }

    // REGISTRAR MOVIMIENTO
    public async Task<IActionResult> Create()
    {
        await CargarProductos();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovimientoInventario movimiento)
    {
        if (movimiento.Tipo != "Entrada" &&
            movimiento.Tipo != "Salida")
        {
            ModelState.AddModelError(
                "Tipo",
                "Debe seleccionar Entrada o Salida.");
        }

        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == movimiento.ProductoId);

        if (producto == null)
        {
            ModelState.AddModelError(
                "ProductoId",
                "El producto seleccionado no existe.");
        }
        else if (movimiento.Cantidad > 0 &&
                 movimiento.Tipo == "Salida" &&
                 movimiento.Cantidad > producto.Stock)
        {
            ModelState.AddModelError(
                "Cantidad",
                $"Stock insuficiente. Existencias disponibles: {producto.Stock}.");
        }

        if (ModelState.IsValid && producto != null)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync();

            try
            {
                if (movimiento.Tipo == "Entrada")
                {
                    producto.Stock += movimiento.Cantidad;
                }
                else
                {
                    producto.Stock -= movimiento.Cantidad;
                }

                movimiento.Fecha = DateTime.UtcNow;

                _context.MovimientosInventario.Add(movimiento);

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();

                TempData["Mensaje"] =
                    "Movimiento de inventario registrado correctamente.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaccion.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    "No se pudo registrar el movimiento. Inténtelo nuevamente.");
            }
        }

        await CargarProductos(movimiento.ProductoId);
        return View(movimiento);
    }

    // CARGAR PRODUCTOS EN EL SELECTOR
    private async Task CargarProductos(int? productoId = null)
    {
        ViewBag.Productos = new SelectList(
            await _context.Productos
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync(),
            "Id",
            "Nombre",
            productoId);
    }
}
