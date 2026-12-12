
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize]
public class MovimientosInventarioController : Controller
{
    private readonly ApplicationDbContext _context;

    public MovimientosInventarioController(ApplicationDbContext context)
    {
        _context = context;
    }

    // HISTORIAL DE MOVIMIENTOS
    public async Task<IActionResult> Index(string? buscar, string? tipo)
    {
        var movimientos = _context.MovimientosInventario
            .Include(m => m.Producto)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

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

    // MOSTRAR FORMULARIO PARA REGISTRAR MOVIMIENTO
    // SOLO ADMINISTRADOR
    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await CargarProductos();

        return View();
    }

    // REGISTRAR MOVIMIENTO
    // SOLO ADMINISTRADOR
    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovimientoInventario movimiento)
    {
        // VALIDAR TIPO DE MOVIMIENTO
        if (movimiento.Tipo != "Entrada" &&
            movimiento.Tipo != "Salida")
        {
            ModelState.AddModelError(
                nameof(movimiento.Tipo),
                "Debe seleccionar Entrada o Salida.");
        }

        // VALIDAR CANTIDAD
        if (movimiento.Cantidad <= 0)
        {
            ModelState.AddModelError(
                nameof(movimiento.Cantidad),
                "La cantidad debe ser mayor que cero.");
        }

        // BUSCAR PRODUCTO
        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == movimiento.ProductoId);

        if (producto == null)
        {
            ModelState.AddModelError(
                nameof(movimiento.ProductoId),
                "El producto seleccionado no existe.");
        }
        else if (!producto.Activo)
        {
            ModelState.AddModelError(
                nameof(movimiento.ProductoId),
                "No se pueden registrar movimientos manuales para productos inactivos.");
        }
        else if (movimiento.Cantidad > 0 &&
                 movimiento.Tipo == "Salida" &&
                 movimiento.Cantidad > producto.Stock)
        {
            ModelState.AddModelError(
                nameof(movimiento.Cantidad),
                $"Stock insuficiente. Existencias disponibles: {producto.Stock}.");
        }

        // SI HAY ERRORES, VOLVER AL FORMULARIO
        if (!ModelState.IsValid || producto == null)
        {
            await CargarProductos(movimiento.ProductoId);

            return View(movimiento);
        }

        // TRANSACCIÓN PARA PROTEGER EL INVENTARIO
        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // ACTUALIZAR EXISTENCIAS
            if (movimiento.Tipo == "Entrada")
            {
                producto.Stock += movimiento.Cantidad;
            }
            else
            {
                producto.Stock -= movimiento.Cantidad;
            }

            // CONFIGURAR EL MOVIMIENTO
            movimiento.Fecha = DateTime.UtcNow;

            // LOS MOVIMIENTOS MANUALES NO PERTENECEN A UNA COMPRA
            movimiento.CompraId = null;
            movimiento.Compra = null;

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

            await CargarProductos(movimiento.ProductoId);

            return View(movimiento);
        }
    }

    // CARGAR PRODUCTOS ACTIVOS EN EL SELECTOR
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
