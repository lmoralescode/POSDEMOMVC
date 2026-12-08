
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;

namespace PuntoVenta.Controllers;

public class ProductosController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductosController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE PRODUCTOS
    public async Task<IActionResult> Index(string buscar)
    {
        var productos = _context.Productos.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            productos = productos.Where(p =>
                p.Nombre.Contains(buscar) ||
                p.Categoria.Contains(buscar) ||
                (p.CodigoBarras != null && p.CodigoBarras.Contains(buscar)));
        }

        ViewBag.Buscar = buscar;

        return View(await productos
            .OrderBy(p => p.Nombre)
            .ToListAsync());
    }

    // DETALLES
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
            return NotFound();

        return View(producto);
    }

    // REGISTRAR
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Productos producto)
    {
        if (await _context.Productos.AnyAsync(p =>
            p.CodigoBarras == producto.CodigoBarras &&
            p.CodigoBarras != null))
        {
            ModelState.AddModelError(
                "CodigoBarras",
                "Este código de barras ya está registrado.");
        }

        if (ModelState.IsValid)
        {
            producto.FechaRegistro = DateTime.UtcNow;
            producto.Activo = true;

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Producto registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        return View(producto);
    }

    // EDITAR
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var producto = await _context.Productos.FindAsync(id);

        if (producto == null)
            return NotFound();

        return View(producto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Productos producto)
    {
        if (id != producto.Id)
            return NotFound();

        if (await _context.Productos.AnyAsync(p =>
            p.CodigoBarras == producto.CodigoBarras &&
            p.CodigoBarras != null &&
            p.Id != producto.Id))
        {
            ModelState.AddModelError(
                "CodigoBarras",
                "Este código de barras ya está registrado.");
        }

        if (ModelState.IsValid)
        {
            var existente = await _context.Productos.FindAsync(id);

            if (existente == null)
                return NotFound();

            existente.Nombre = producto.Nombre;
            existente.Descripcion = producto.Descripcion;
            existente.CodigoBarras = producto.CodigoBarras;
            existente.Categoria = producto.Categoria;
            existente.PrecioCompra = producto.PrecioCompra;
            existente.PrecioVenta = producto.PrecioVenta;
            existente.Stock = producto.Stock;
            existente.StockMinimo = producto.StockMinimo;
            existente.Activo = producto.Activo;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Producto actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        return View(producto);
    }

    // ELIMINAR
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
            return NotFound();

        return View(producto);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var producto = await _context.Productos.FindAsync(id);

        if (producto != null)
        {
            _context.Productos.Remove(producto);
            await _context.SaveChangesAsync();
        }

        TempData["Mensaje"] = "Producto eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }
}
