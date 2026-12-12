using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using Microsoft.AspNetCore.Authorization;

namespace POSMVCDEMO.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class VendedoresController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VendedoresController(ApplicationDbContext context)
        {
            _context = context;
        }

        // LISTAR VENDEDORES
        public async Task<IActionResult> Index()
        {
            var vendedores = await _context.Vendedores
                .OrderBy(v => v.Nombre)
                .ToListAsync();

            return View(vendedores);
        }

        // DETALLES DEL VENDEDOR
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var vendedor = await _context.Vendedores
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vendedor == null)
                return NotFound();

            return View(vendedor);
        }

        // FORMULARIO DE REGISTRO
        public IActionResult Create()
        {
            return View();
        }

        // GUARDAR VENDEDOR
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Vendedor vendedor)
        {
            if (!ModelState.IsValid)
                return View(vendedor);

            vendedor.FechaRegistro = DateTime.Now;
            vendedor.Activo = true;

            _context.Vendedores.Add(vendedor);

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Vendedor registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // FORMULARIO DE EDICIÓN
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var vendedor = await _context.Vendedores.FindAsync(id);

            if (vendedor == null)
                return NotFound();

            return View(vendedor);
        }

        // ACTUALIZAR VENDEDOR
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Vendedor vendedor)
        {
            if (id != vendedor.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(vendedor);

            var vendedorExistente = await _context.Vendedores
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vendedorExistente == null)
                return NotFound();

            vendedorExistente.Nombre = vendedor.Nombre;
            vendedorExistente.Cedula = vendedor.Cedula;
            vendedorExistente.Telefono = vendedor.Telefono;
            vendedorExistente.Direccion = vendedor.Direccion;
            vendedorExistente.PorcentajeComision = vendedor.PorcentajeComision;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Vendedor actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // ACTIVAR / DESACTIVAR VENDEDOR
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var vendedor = await _context.Vendedores.FindAsync(id);

            if (vendedor == null)
                return NotFound();

            vendedor.Activo = !vendedor.Activo;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = vendedor.Activo
                ? "Vendedor activado correctamente."
                : "Vendedor desactivado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}
