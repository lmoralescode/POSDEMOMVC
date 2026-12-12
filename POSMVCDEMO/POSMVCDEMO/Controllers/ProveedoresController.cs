using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize(Roles = "Administrador")]
public class ProveedoresController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProveedoresController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE PROVEEDORES
    public async Task<IActionResult> Index(string? buscar)
    {
        var consulta = _context.Proveedores.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(p =>
                (p.CodigoProveedor != null &&
                 p.CodigoProveedor.Contains(buscar)) ||
                p.Nombre.Contains(buscar) ||
                (p.RNC != null && p.RNC.Contains(buscar)) ||
                (p.Telefono != null && p.Telefono.Contains(buscar)));
        }

        ViewBag.Buscar = buscar;

        var proveedores = await consulta
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        return View(proveedores);
    }

    // REGISTRAR PROVEEDOR
    public IActionResult Create()
    {
        return View(new Proveedor());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Proveedor proveedor)
    {
        if (!ModelState.IsValid)
            return View(proveedor);

        // EL CÓDIGO SE GENERA AUTOMÁTICAMENTE
        proveedor.CodigoProveedor = null;

        proveedor.FechaRegistro = DateTime.UtcNow;
        proveedor.Activo = true;

        _context.Proveedores.Add(proveedor);

        // PRIMER GUARDADO PARA OBTENER EL ID
        await _context.SaveChangesAsync();

        // GENERAR CÓDIGO DEL PROVEEDOR
        proveedor.CodigoProveedor =
            $"PRO-{proveedor.Id:D7}";

        // SEGUNDO GUARDADO PARA REGISTRAR EL CÓDIGO
        await _context.SaveChangesAsync();

        TempData["MensajeExito"] =
            $"El proveedor se registró correctamente. Código: {proveedor.CodigoProveedor}";

        return RedirectToAction(nameof(Index));
    }

    // EDITAR PROVEEDOR
    public async Task<IActionResult> Edit(int id)
    {
        var proveedor = await _context.Proveedores
            .FirstOrDefaultAsync(p => p.Id == id);

        if (proveedor == null)
            return NotFound();

        return View(proveedor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        Proveedor proveedor)
    {
        if (id != proveedor.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(proveedor);

        var proveedorExistente = await _context.Proveedores
            .FirstOrDefaultAsync(p => p.Id == id);

        if (proveedorExistente == null)
            return NotFound();

        proveedorExistente.Nombre = proveedor.Nombre;
        proveedorExistente.RNC = proveedor.RNC;
        proveedorExistente.Contacto = proveedor.Contacto;
        proveedorExistente.Telefono = proveedor.Telefono;
        proveedorExistente.Correo = proveedor.Correo;
        proveedorExistente.Direccion = proveedor.Direccion;

        await _context.SaveChangesAsync();

        TempData["MensajeExito"] =
            "El proveedor se actualizó correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // ACTIVAR / DESACTIVAR PROVEEDOR
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id)
    {
        var proveedor = await _context.Proveedores
            .FirstOrDefaultAsync(p => p.Id == id);

        if (proveedor == null)
            return NotFound();

        proveedor.Activo = !proveedor.Activo;

        await _context.SaveChangesAsync();

        TempData["MensajeExito"] = proveedor.Activo
            ? "El proveedor fue activado correctamente."
            : "El proveedor fue desactivado correctamente.";

        return RedirectToAction(nameof(Index));
    }
}
