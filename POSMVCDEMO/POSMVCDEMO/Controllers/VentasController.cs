using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.Models.ViewModels;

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
        model.Detalles ??= new List<DetalleVentaViewModel>();

        // VALIDAR CLIENTE
        if (model.ClienteId <= 0)
        {
            ModelState.AddModelError(
                nameof(model.ClienteId),
                "Debe seleccionar un cliente."
            );
        }
        else
        {
            bool clienteExiste = await _context.Clientes
                .AnyAsync(c => c.Id == model.ClienteId && c.Activo);

            if (!clienteExiste)
            {
                ModelState.AddModelError(
                    nameof(model.ClienteId),
                    "El cliente seleccionado no está disponible."
                );
            }
        }

        // VALIDAR MÉTODO DE PAGO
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

        // VALIDAR CONDICIÓN DE VENTA
        string[] condicionesVenta =
        {
            "Credito",
            "Contado",
            "Consignacion"
        };

        if (!condicionesVenta.Contains(model.CondicionVenta))
        {
            ModelState.AddModelError(
                nameof(model.CondicionVenta),
                "Seleccione una condición de venta válida."
            );
        }

        // VALIDAR DETALLES
        if (!model.Detalles.Any())
        {
            ModelState.AddModelError(
                "",
                "Debe agregar al menos un producto a la venta."
            );
        }

        if (model.Detalles.Any(d =>
            d.ProductoId <= 0 || d.Cantidad <= 0))
        {
            ModelState.AddModelError(
                "",
                "Revise los productos y las cantidades ingresadas."
            );
        }

        if (!ModelState.IsValid)
        {
            await CargarListas();
            return View(model);
        }

        // AGRUPAR PRODUCTOS REPETIDOS
        var cantidades = model.Detalles
            .GroupBy(d => d.ProductoId)
            .Select(g => new
            {
                ProductoId = g.Key,
                Cantidad = g.Sum(d => d.Cantidad)
            })
            .ToList();

        var idsProductos = cantidades
            .Select(d => d.ProductoId)
            .ToList();

        // OBTENER PRODUCTOS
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

        // CALCULAR IMPORTES EN EL SERVIDOR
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

        // TRANSACCIÓN
        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var venta = new Ventas
            {
                NumeroVenta =
                    $"VTA-{DateTime.Now:yyyyMMddHHmmss}-" +
                    Guid.NewGuid().ToString("N")[..4].ToUpper(),

                ClienteId = model.ClienteId,
                FechaVenta = DateTime.Now,
                Subtotal = subtotal,
                PorcentajeItbis = porcentajeItbis,
                MontoItbis = montoItbis,
                Total = total,
                MetodoPago = model.MetodoPago,
                CondicionVenta = model.CondicionVenta,
                Observacion = model.Observacion,
                Estado = "Completada"
            };

            // DETALLES Y DESCUENTO DE INVENTARIO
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
        catch
        {
            await transaccion.RollbackAsync();

            ModelState.AddModelError(
                "",
                "No fue posible registrar la venta. No se guardaron los cambios."
            );

            await CargarListas();
            return View(model);
        }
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

        ViewBag.ProductosDatos = productos;
    }
}
