
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize]
public class ClientesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClientesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE CLIENTES
    public async Task<IActionResult> Index(string? buscar)
    {
        var consulta = _context.Clientes.AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(c =>
                (c.CodigoCliente != null && c.CodigoCliente.Contains(buscar)) ||
                c.Nombre.Contains(buscar) ||
                c.Apellidos.Contains(buscar) ||
                (c.Cedula != null && c.Cedula.Contains(buscar)) ||
                (c.RNC != null && c.RNC.Contains(buscar)) ||
                (c.Telefono != null && c.Telefono.Contains(buscar)) ||
                (c.Correo != null && c.Correo.Contains(buscar)));
        }

        ViewData["Buscar"] = buscar;

        var clientes = await consulta
            .OrderBy(c => c.Nombre)
            .ThenBy(c => c.Apellidos)
            .ToListAsync();

        return View(clientes);
    }

    // DETALLES DEL CLIENTE
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var cliente = await _context.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente == null)
            return NotFound();

        return View(cliente);
    }

    // FORMULARIO PARA REGISTRAR CLIENTE
    public IActionResult Create()
    {
        return View();
    }

    // GUARDAR CLIENTE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Nombre,Apellidos,Cedula,RNC,Telefono,Correo,Direccion,Activo")]
        Cliente cliente)
    {
        NormalizarDatos(cliente);

        if (!ModelState.IsValid)
            return View(cliente);

        if (await CedulaExiste(cliente.Cedula))
        {
            ModelState.AddModelError(
                nameof(cliente.Cedula),
                "Esta cédula ya está registrada."
            );

            return View(cliente);
        }

        cliente.FechaRegistro = DateTime.UtcNow;
        cliente.CodigoCliente = null;

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        // GENERAR CÓDIGO AUTOMÁTICO
        cliente.CodigoCliente = $"CL-{cliente.Id:D7}";

        await _context.SaveChangesAsync();

        TempData["Mensaje"] =
            $"Cliente registrado correctamente. Código: {cliente.CodigoCliente}";

        return RedirectToAction(nameof(Index));
    }

    // FORMULARIO PARA EDITAR CLIENTE
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var cliente = await _context.Clientes.FindAsync(id);

        if (cliente == null)
            return NotFound();

        return View(cliente);
    }

    // ACTUALIZAR CLIENTE
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Nombre,Apellidos,Cedula,RNC,Telefono,Correo,Direccion,Activo")]
        Cliente cliente)
    {
        if (id != cliente.Id)
            return NotFound();

        NormalizarDatos(cliente);

        if (!ModelState.IsValid)
            return View(cliente);

        var clienteExistente = await _context.Clientes.FindAsync(id);

        if (clienteExistente == null)
            return NotFound();

        if (await CedulaExiste(cliente.Cedula, id))
        {
            ModelState.AddModelError(
                nameof(cliente.Cedula),
                "Esta cédula ya pertenece a otro cliente."
            );

            return View(cliente);
        }

        clienteExistente.Nombre = cliente.Nombre;
        clienteExistente.Apellidos = cliente.Apellidos;
        clienteExistente.Cedula = cliente.Cedula;
        clienteExistente.RNC = cliente.RNC;
        clienteExistente.Telefono = cliente.Telefono;
        clienteExistente.Correo = cliente.Correo;
        clienteExistente.Direccion = cliente.Direccion;
        clienteExistente.Activo = cliente.Activo;

        await _context.SaveChangesAsync();

        TempData["Mensaje"] = "Cliente actualizado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // CONFIRMAR ELIMINACIÓN
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var cliente = await _context.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente == null)
            return NotFound();

        ViewBag.TieneVentas = await _context.Ventas
            .AnyAsync(v => v.ClienteId == id);

        return View(cliente);
    }

    // ELIMINAR CLIENTE SIN VENTAS
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);

        if (cliente == null)
            return NotFound();

        var tieneVentas = await _context.Ventas
            .AnyAsync(v => v.ClienteId == id);

        if (tieneVentas)
        {
            TempData["Error"] =
                "Este cliente tiene ventas registradas. No se puede eliminar; debes desactivarlo.";

            return RedirectToAction(nameof(Index));
        }

        _context.Clientes.Remove(cliente);
        await _context.SaveChangesAsync();

        TempData["Mensaje"] = "Cliente eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // DESACTIVAR CLIENTE CON VENTAS
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);

        if (cliente == null)
            return NotFound();

        var tieneVentas = await _context.Ventas
            .AnyAsync(v => v.ClienteId == id);

        if (!tieneVentas)
        {
            TempData["Error"] =
                "Este cliente no tiene ventas registradas. Puedes eliminarlo si lo deseas.";

            return RedirectToAction(nameof(Index));
        }

        cliente.Activo = false;

        await _context.SaveChangesAsync();

        TempData["Mensaje"] =
            "Cliente desactivado correctamente. Su historial de ventas se ha conservado.";

        return RedirectToAction(nameof(Index));
    }

    // NORMALIZAR LOS DATOS
    private static void NormalizarDatos(Cliente cliente)
    {
        cliente.Nombre = cliente.Nombre?.Trim() ?? string.Empty;
        cliente.Apellidos = cliente.Apellidos?.Trim() ?? string.Empty;

        cliente.Cedula = string.IsNullOrWhiteSpace(cliente.Cedula)
            ? null
            : cliente.Cedula.Trim();

        cliente.RNC = string.IsNullOrWhiteSpace(cliente.RNC)
            ? null
            : cliente.RNC.Trim();

        cliente.Telefono = string.IsNullOrWhiteSpace(cliente.Telefono)
            ? null
            : cliente.Telefono.Trim();

        cliente.Correo = string.IsNullOrWhiteSpace(cliente.Correo)
            ? null
            : cliente.Correo.Trim();

        cliente.Direccion = string.IsNullOrWhiteSpace(cliente.Direccion)
            ? null
            : cliente.Direccion.Trim();
    }

    // COMPROBAR QUE LA CÉDULA NO ESTÉ REGISTRADA
    private async Task<bool> CedulaExiste(
        string? cedula,
        int? excluirId = null)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return false;

        var cedulaNormalizada = cedula.Trim().ToLower();

        return await _context.Clientes.AnyAsync(c =>
            c.Cedula != null &&
            c.Cedula.ToLower() == cedulaNormalizada &&
            (excluirId == null || c.Id != excluirId));
    }
}
