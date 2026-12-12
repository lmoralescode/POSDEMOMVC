
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize]
public class ConducesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ConducesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE CONDUCES
    public async Task<IActionResult> Index(
        string? buscar,
        DateTime? desde,
        DateTime? hasta,
        string? condicion)
    {
        var consulta = _context.Ventas
            .Include(v => v.Cliente)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(v =>
                v.NumeroVenta.Contains(buscar) ||
                (v.Cliente != null &&
                 (v.Cliente.Nombre.Contains(buscar) ||
                  v.Cliente.Apellidos.Contains(buscar)))
            );
        }

        if (desde.HasValue)
        {
            consulta = consulta.Where(v =>
                v.FechaVenta >= desde.Value.Date);
        }

        if (hasta.HasValue)
        {
            var fechaLimite = hasta.Value.Date.AddDays(1);

            consulta = consulta.Where(v =>
                v.FechaVenta < fechaLimite);
        }

        if (!string.IsNullOrWhiteSpace(condicion))
        {
            consulta = consulta.Where(v =>
                v.CondicionVenta == condicion);
        }

        var conduces = await consulta
            .OrderByDescending(v => v.FechaVenta)
            .ToListAsync();

        ViewBag.Buscar = buscar;
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
        ViewBag.Condicion = condicion;

        return View(conduces);
    }

    // DETALLE E IMPRESIÓN DEL CONDUCE

    // DETALLE E IMPRESIÓN DEL CONDUCE
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var conduce = await _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Vendedor)
            .Include(v => v.Detalles)
                .ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (conduce == null)
        {
            return NotFound();
        }

        return View(conduce);
    }

}
