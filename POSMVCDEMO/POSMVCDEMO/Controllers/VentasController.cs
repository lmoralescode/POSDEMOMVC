
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.Controllers;

public class VentasController : Controller
{
    private readonly ApplicationDbContext _context;

    public VentasController(ApplicationDbContext context)
    {
        _context = context;
    }

    // HISTORIAL DE VENTAS
    public async Task<IActionResult> Index()
    {
        var ventas = await _context.Ventas
            .Include(v => v.Cliente)
            .OrderByDescending(v => v.FechaVenta)
            .ToListAsync();

        return View(ventas);
    }

    // FORMULARIO PARA NUEVA VENTA
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await CargarListas();

        return View(new VentaViewModel());
    }

    // REGISTRAR VENTA
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VentaViewModel model)
    {
        var detallesRecibidos = model.Detalles
            ?? new List<DetalleVentaViewModel>();

        if (!detallesRecibidos.Any())
        {
            ModelState.AddModelError(
                "",
                "Debe agregar al menos un producto a la venta."
            );
        }

        string[] metodosPago =
        {
            "Efectivo",
            "Tarjeta",
            "Transferencia",
            "Cheque"
        };

        if (!metodosPago.Contains(model.MetodoPago))
        {
            ModelState.AddModelError(
                nameof(model.MetodoPago),
                "Seleccione un método de pago válido."
            );
        }

        if (model.ClienteId.HasValue)
        {
            bool clienteExiste = await _context.Clientes
                .AnyAsync(c =>
                    c.Id == model.ClienteId.Value && c.Activo);

            if (!clienteExiste)
            {
                ModelState.AddModelError(
                    nameof(model.ClienteId),
                    "El cliente seleccionado no está disponible."
                );
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarListas();
            return View(model);
        }

        // AGRUPAR PRODUCTOS REPETIDOS
        var cantidades = detallesRecibidos
            .GroupBy(d => d.ProductoId)
                    .Select(g => new
            {
                ProductoId = g.Key,
                Cantidad = g.Sum(d => d.Cantidad)
            })
            .ToList();

        if (cantidades.Any(d => d.Cantidad <= 0))
        {
            ModelState.AddModelError(
                "",
                "Las cantidades de los productos deben ser mayores que cero."
            );

            await CargarListas();
            return View(model);
        }

        var idsProductos = cantidades
            .Select(d => d.ProductoId)
            .ToList();

        // OBTENER PRODUCTOS EXISTENTES
        var productos = await _context.Productos
            .Where(p => idsProductos.Contains(p.Id))
            .ToListAsync();

        if (productos.Count != idsProductos.Distinct().Count())
        {
            ModelState.AddModelError(
                "",
                "Uno o más productos seleccionados no existen."
            );

            await CargarListas();
            return View(model);
        }

        // VALIDAR EXISTENCIAS
        foreach (var detalle in cantidades)
        {
            var producto = productos.First(
                p => p.Id == detalle.ProductoId
            );

            if (!producto.Activo)
            {
                ModelState.AddModelError(
                    "",
                    $"El producto {producto.Nombre} está inactivo."
                );
            }
            else if (producto.Stock < detalle.Cantidad)
            {
                ModelState.AddModelError(
                    "",
                    $"Existencias insuficientes para {producto.Nombre}. " +
                    $"Disponibles: {producto.Stock}."
                );
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarListas();
            return View(model);
        }

        // CALCULAR SUBTOTAL E ITBIS
        decimal subtotal = 0;

        foreach (var detalle in cantidades)
        {
            var producto = productos.First(
                p => p.Id == detalle.ProductoId
            );

            subtotal += producto.PrecioVenta * detalle.Cantidad;
        }

        subtotal = Math.Round(subtotal, 2);

        decimal porcentajeItbis = 18m;

        decimal montoItbis = Math.Round(
            subtotal * porcentajeItbis / 100m,
            2
        );

        decimal total = subtotal + montoItbis;

        // INICIAR TRANSACCIÓN
        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        // CREAR VENTA
        var venta = new Ventas
        {
            NumeroVenta =
                $"VTA-{DateTime.Now:yyyyMMddHHmmss}-" +
                Guid.NewGuid().ToString("N")[..4].ToUpper(),

            ClienteId = (int)model.ClienteId,
            FechaVenta = DateTime.Now,
            Subtotal = subtotal,
            PorcentajeItbis = porcentajeItbis,
            MontoItbis = montoItbis,
            Total = total,
            MetodoPago = model.MetodoPago,
            Observacion = model.Observacion,
            Estado = "Completada"
        };

        // CREAR DETALLES Y DESCONTAR INVENTARIO
        foreach (var detalle in cantidades)
        {
            var producto = productos.First(
                p => p.Id == detalle.ProductoId
            );

            decimal precioUnitario = producto.PrecioVenta;

            decimal importe = Math.Round(
                precioUnitario * detalle.Cantidad,
                2
            );

            venta.Detalles.Add(new DetalleVentas
            {
                ProductoId = producto.Id,
                Cantidad = detalle.Cantidad,
                PrecioUnitario = precioUnitario,
                Subtotal = importe
            });

            // DESCONTAR EXISTENCIAS
            producto.Stock -= detalle.Cantidad;
        }

        _context.Ventas.Add(venta);

        await _context.SaveChangesAsync();

        await transaccion.CommitAsync();

        TempData["MensajeExito"] =
            "La venta se registró correctamente.";

        return RedirectToAction(
            nameof(Details),
            new { id = venta.Id }
        );
    }

    // DETALLES DE UNA VENTA
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var venta = await _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Detalles)
                .ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null)
        {
            return NotFound();
        }

        return View(venta);
    }

    // CARGAR CLIENTES Y PRODUCTOS
    private async Task CargarListas()
    {
        var clientes = await _context.Clientes
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        var productos = await _context.Productos
            .Where(p => p.Activo && p.Stock > 0)
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        ViewBag.Clientes = new SelectList(
            clientes,
            "Id",
            "NombreCompleto"
        );

        ViewBag.Productos = new SelectList(
            productos,
            "Id",
            "Nombre"
        );

        // INFORMACIÓN PARA EL CARRITO DE LA VISTA
        ViewBag.ProductosDatos = productos;
    }
}
