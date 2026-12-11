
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
    public async Task<IActionResult> Index(string? buscar)
    {
        var productos = _context.Productos.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            productos = productos.Where(p =>
                p.Nombre.Contains(buscar) ||
                p.Categoria.Contains(buscar) ||
                (p.CodigoBarras != null &&
                 p.CodigoBarras.Contains(buscar)));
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
        return View(new Productos());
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
                nameof(producto.CodigoBarras),
                "Este código de barras ya está registrado.");
        }

        if (!ModelState.IsValid)
            return View(producto);

        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {
            producto.FechaRegistro = DateTime.UtcNow;
            producto.Activo = true;

            _context.Productos.Add(producto);

            // Guardar primero para obtener el ID del producto.
            await _context.SaveChangesAsync();

            // Registrar la existencia inicial en el historial.
            if (producto.Stock > 0)
            {
                var movimiento = new MovimientoInventario
                {
                    ProductoId = producto.Id,
                    Tipo = "Entrada",
                    Cantidad = producto.Stock,
                    Fecha = DateTime.UtcNow,
                    CompraId = null,
                    Observacion = "Existencia inicial al registrar el producto."
                };

                _context.MovimientosInventario.Add(movimiento);

                await _context.SaveChangesAsync();
            }

            await transaccion.CommitAsync();

            TempData["Mensaje"] =
                "Producto registrado correctamente y existencia inicial agregada al inventario.";

            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaccion.RollbackAsync();

            ModelState.AddModelError(
                "",
                "No se pudo registrar el producto y su existencia inicial. Inténtalo nuevamente.");

            return View(producto);
        }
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

        var existente = await _context.Productos.FindAsync(id);

        if (existente == null)
            return NotFound();

        // CONSERVAR EXISTENCIAS Y FECHA DE REGISTRO
        // NO SE PERMITE MODIFICAR EL STOCK DESDE ESTA PANTALLA.
        producto.Stock = existente.Stock;
        producto.FechaRegistro = existente.FechaRegistro;

        if (await _context.Productos.AnyAsync(p =>
            p.CodigoBarras == producto.CodigoBarras &&
            p.CodigoBarras != null &&
            p.Id != id))
        {
            ModelState.AddModelError(
                nameof(producto.CodigoBarras),
                "Este código de barras ya está registrado.");
        }

        if (ModelState.IsValid)
        {
            existente.Nombre = producto.Nombre;
            existente.Descripcion = producto.Descripcion;
            existente.CodigoBarras = producto.CodigoBarras;
            existente.Categoria = producto.Categoria;
            existente.PrecioCompra = producto.PrecioCompra;
            existente.PrecioVenta = producto.PrecioVenta;
            existente.StockMinimo = producto.StockMinimo;
            existente.Activo = producto.Activo;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "Producto actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        return View(producto);
    }

    // CONFIRMAR ELIMINACIÓN O DESACTIVACIÓN
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
            return NotFound();

        ViewBag.TieneOperaciones =
            await TieneOperacionesAsync(producto.Id);

        return View(producto);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var producto = await _context.Productos.FindAsync(id);

        if (producto == null)
            return NotFound();

        // VERIFICAR SI EL PRODUCTO TIENE HISTORIAL
        var tieneOperaciones =
            await TieneOperacionesAsync(producto.Id);

        if (tieneOperaciones)
        {
            // CONSERVAR EL HISTORIAL Y DESACTIVAR
            producto.Activo = false;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "El producto tiene operaciones registradas. " +
                "Se desactivó para conservar su historial.";
        }
        else
        {
            // ELIMINAR SOLAMENTE SI NO TIENE OPERACIONES
            _context.Productos.Remove(producto);

            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "Producto eliminado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    // COMPROBAR SI EXISTEN VENTAS, COMPRAS O MOVIMIENTOS
    private async Task<bool> TieneOperacionesAsync(int productoId)
    {
        var tieneVentas = await _context.DetallesVenta
            .AnyAsync(d => d.ProductoId == productoId);

        if (tieneVentas)
            return true;

        var tieneCompras = await _context.DetallesCompra
            .AnyAsync(d => d.ProductoId == productoId);

        if (tieneCompras)
            return true;

        var tieneMovimientos = await _context.MovimientosInventario
            .AnyAsync(m => m.ProductoId == productoId);

        return tieneMovimientos;
    }
}
