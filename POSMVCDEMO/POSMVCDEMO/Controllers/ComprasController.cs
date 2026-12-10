
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.Models.ViewModels;

namespace PuntoVenta.Controllers;

public class ComprasController : Controller
{
    private readonly ApplicationDbContext _context;

    public ComprasController(ApplicationDbContext context)
    {
        _context = context;
    }

    // HISTORIAL DE COMPRAS
    public async Task<IActionResult> Index(string? buscar)
    {
        var consulta = _context.Compras
            .Include(c => c.Proveedor)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(c =>
                c.NumeroCompra.Contains(buscar) ||
                (c.NumeroDocumento != null &&
                 c.NumeroDocumento.Contains(buscar)) ||
                (c.Proveedor != null &&
                 c.Proveedor.Nombre.Contains(buscar)));
        }

        ViewBag.Buscar = buscar;

        var compras = await consulta
            .OrderByDescending(c => c.FechaCompra)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

        return View(compras);
    }

    // MOSTRAR COMPRA PARA EDITAR
    public async Task<IActionResult> Edit(int id)
    {
        var compra = await _context.Compras
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null)
        {
            return NotFound();
        }

        await CargarListasEdicion(compra.Id, compra.ProveedorId);

        var model = new CompraViewModel
        {
            Id = compra.Id,
            ProveedorId = compra.ProveedorId,
            NumeroCompra = compra.NumeroCompra,
            NumeroDocumento = compra.NumeroDocumento,
            FechaCompra = compra.FechaCompra,
            PorcentajeItbis = compra.PorcentajeItbis,
            Observacion = compra.Observacion,

            Detalles = compra.Detalles.Select(d => new DetalleCompraViewModel
            {
                ProductoId = d.ProductoId,
                Cantidad = d.Cantidad,
                PrecioUnitario = d.PrecioUnitario
            }).ToList()
        };

        return View(model);
    }

    // GUARDAR MODIFICACIÓN DE COMPRA
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CompraViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        model.Detalles ??= new List<DetalleCompraViewModel>();

        var compra = await _context.Compras
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null)
        {
            return NotFound();
        }

        if (model.Detalles.Count == 0)
        {
            ModelState.AddModelError(
                "Detalles",
                "Debe agregar al menos un producto.");
        }

        if (model.Detalles.Any(d =>
            d.ProductoId <= 0 || d.Cantidad <= 0 || d.PrecioUnitario <= 0))
        {
            ModelState.AddModelError(
                "Detalles",
                "Verifique que todos los productos tengan una cantidad y un costo válidos.");
        }

        var numeroCompra = model.NumeroCompra?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(numeroCompra) &&
            await _context.Compras.AnyAsync(c =>
                c.Id != id && c.NumeroCompra == numeroCompra))
        {
            ModelState.AddModelError(
                "NumeroCompra",
                "Este número de compra ya está registrado.");
        }

        var proveedorValido = await _context.Proveedores.AnyAsync(p =>
            p.Id == model.ProveedorId &&
            (p.Activo || p.Id == compra.ProveedorId));

        if (!proveedorValido)
        {
            ModelState.AddModelError(
                "ProveedorId",
                "El proveedor seleccionado no existe o está inactivo.");
        }

        var idsOriginales = compra.Detalles
            .Select(d => d.ProductoId)
            .Distinct()
            .ToList();

        var idsNuevos = model.Detalles
            .Select(d => d.ProductoId)
            .Where(idProducto => idProducto > 0)
            .Distinct()
            .ToList();

        var todosLosIds = idsOriginales
            .Union(idsNuevos)
            .ToList();

        var productos = await _context.Productos
            .Where(p => todosLosIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        if (productos.Count != todosLosIds.Count)
        {
            ModelState.AddModelError(
                "Detalles",
                "Uno o más productos de la compra no existen.");
        }
        else
        {
            foreach (var productoId in idsNuevos)
            {
                if (!productos[productoId].Activo &&
                    !idsOriginales.Contains(productoId))
                {
                    ModelState.AddModelError(
                        "Detalles",
                        "No se pueden agregar productos que estén inactivos.");
                    break;
                }
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarListasEdicion(compra.Id, model.ProveedorId);
            return View(model);
        }

        // CANTIDADES ORIGINALES POR PRODUCTO
        var cantidadesOriginales = compra.Detalles
            .GroupBy(d => d.ProductoId)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(d => d.Cantidad));

        // NUEVAS CANTIDADES POR PRODUCTO
        var cantidadesNuevas = model.Detalles
            .GroupBy(d => d.ProductoId)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(d => d.Cantidad));

        // VERIFICAR QUE EL INVENTARIO NO QUEDE NEGATIVO
        foreach (var productoId in todosLosIds)
        {
            var cantidadAnterior = cantidadesOriginales
                .GetValueOrDefault(productoId, 0);

            var cantidadNueva = cantidadesNuevas
                .GetValueOrDefault(productoId, 0);

            var diferencia = cantidadNueva - cantidadAnterior;

            if (productos[productoId].Stock + diferencia < 0)
            {
                ModelState.AddModelError(
                    "Detalles",
                    $"No se puede reducir la compra del producto " +
                    $"{productos[productoId].Nombre}, porque no hay existencias suficientes.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarListasEdicion(compra.Id, model.ProveedorId);
            return View(model);
        }

        // NORMALIZAR COSTOS A DOS DECIMALES
        foreach (var detalle in model.Detalles)
        {
            detalle.PrecioUnitario = Math.Round(
                detalle.PrecioUnitario,
                2,
                MidpointRounding.AwayFromZero);
        }

        var subtotal = model.Detalles.Sum(d =>
            d.Cantidad * d.PrecioUnitario);

        var montoItbis = Math.Round(
            subtotal * model.PorcentajeItbis / 100m, 2);

        var total = subtotal + montoItbis;

        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // ACTUALIZAR DATOS GENERALES
            compra.ProveedorId = model.ProveedorId;
            compra.NumeroCompra = numeroCompra;
            compra.NumeroDocumento = model.NumeroDocumento?.Trim();
            compra.FechaCompra = model.FechaCompra;
            compra.Subtotal = subtotal;
            compra.PorcentajeItbis = model.PorcentajeItbis;
            compra.MontoItbis = montoItbis;
            compra.Total = total;
            compra.Observacion = model.Observacion?.Trim();

            // AJUSTAR INVENTARIO Y REGISTRAR MOVIMIENTOS
            foreach (var productoId in todosLosIds)
            {
                var cantidadAnterior = cantidadesOriginales
                    .GetValueOrDefault(productoId, 0);

                var cantidadNueva = cantidadesNuevas
                    .GetValueOrDefault(productoId, 0);

                var diferencia = cantidadNueva - cantidadAnterior;

                if (diferencia == 0)
                {
                    continue;
                }

                var producto = productos[productoId];

                producto.Stock += diferencia;

                _context.MovimientosInventario.Add(
                    new MovimientoInventario
                    {
                        ProductoId = productoId,
                        Tipo = diferencia > 0 ? "Entrada" : "Salida",
                        Cantidad = Math.Abs(diferencia),
                        Fecha = DateTime.UtcNow,
                        Observacion =
                            $"Ajuste por modificación de compra {numeroCompra}"
                    });
            }

            // ACTUALIZAR EL COSTO DE LOS PRODUCTOS INCLUIDOS
            foreach (var grupo in model.Detalles.GroupBy(d => d.ProductoId))
            {
                var ultimoDetalle = grupo.Last();

                productos[grupo.Key].PrecioCompra =
                    ultimoDetalle.PrecioUnitario;

                productos[grupo.Key].PrecioCompra =
                    Math.Round(
                        ultimoDetalle.PrecioUnitario,
                        2,
                        MidpointRounding.AwayFromZero);
            }

            // REEMPLAZAR LOS DETALLES ANTERIORES
            _context.DetallesCompra.RemoveRange(compra.Detalles);

            foreach (var detalleModel in model.Detalles)
            {
                _context.DetallesCompra.Add(new DetalleCompra
                {
                    CompraId = compra.Id,
                    ProductoId = detalleModel.ProductoId,
                    Cantidad = detalleModel.Cantidad,
                    PrecioUnitario = detalleModel.PrecioUnitario,
                    Subtotal = detalleModel.Cantidad *
                               detalleModel.PrecioUnitario
                });
            }

            await _context.SaveChangesAsync();

            await transaccion.CommitAsync();

            TempData["MensajeExito"] =
                "La compra fue modificada correctamente y el inventario fue ajustado.";

            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaccion.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "Ocurrió un error al modificar la compra. No se guardaron los cambios.");

            await CargarListasEdicion(compra.Id, model.ProveedorId);

            return View(model);
        }
    }

    // CARGAR LISTAS PARA EDITAR UNA COMPRA
    private async Task CargarListasEdicion(
    int compraId,
    int proveedorId)
    {
        ViewBag.Proveedores = new SelectList(
            await _context.Proveedores
                .Where(p => p.Activo || p.Id == proveedorId)
                .OrderBy(p => p.Nombre)
                .ToListAsync(),
            "Id",
            "Nombre",
            proveedorId);

        var idsOriginales = await _context.DetallesCompra
            .Where(d => d.CompraId == compraId)
            .Select(d => d.ProductoId)
            .Distinct()
            .ToListAsync();

        ViewBag.Productos = await _context.Productos
            .Where(p => p.Activo || idsOriginales.Contains(p.Id))
            .OrderBy(p => p.Nombre)
            .Select(p => new
            {
                p.Id,
                p.Nombre,
                p.Categoria,
                p.PrecioCompra,
                p.Stock
            })
            .ToListAsync();
    }

    // REGISTRAR COMPRA
    public async Task<IActionResult> Create()
    {
        await CargarListas();

        return View(new CompraViewModel
        {
            FechaCompra = DateTime.Today,
            PorcentajeItbis = 18m,
            Detalles = new List<DetalleCompraViewModel>
            {
                new()
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompraViewModel model)
    {
        model.Detalles ??= new List<DetalleCompraViewModel>();

        if (model.Detalles.Count == 0)
        {
            ModelState.AddModelError(
                "Detalles",
                "Debe agregar al menos un producto.");
        }

        if (model.Detalles.Any(d => d.ProductoId <= 0))
        {
            ModelState.AddModelError(
                "Detalles",
                "Todos los productos deben estar seleccionados.");
        }

        if (!ModelState.IsValid)
        {
            await CargarListas();
            return View(model);
        }

        var numeroCompra = model.NumeroCompra.Trim();

        if (await _context.Compras.AnyAsync(c =>
            c.NumeroCompra == numeroCompra))
        {
            ModelState.AddModelError(
                "NumeroCompra",
                "Este número de compra ya está registrado.");

            await CargarListas();
            return View(model);
        }

        var productoIds = model.Detalles
            .Select(d => d.ProductoId)
            .Distinct()
            .ToList();

        var productos = await _context.Productos
            .Where(p => productoIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        if (productos.Count != productoIds.Count)
        {
            ModelState.AddModelError(
                "Detalles",
                "Uno o más productos seleccionados no existen.");

            await CargarListas();
            return View(model);
        }

        if (productos.Values.Any(p => !p.Activo))
        {
            ModelState.AddModelError(
                "Detalles",
                "No se pueden comprar productos inactivos.");

            await CargarListas();
            return View(model);
        }

        if (!await _context.Proveedores.AnyAsync(p =>
            p.Id == model.ProveedorId && p.Activo))
        {
            ModelState.AddModelError(
                "ProveedorId",
                "El proveedor seleccionado no existe o está inactivo.");

            await CargarListas();
            return View(model);
        }

        var subtotal = model.Detalles.Sum(d =>
            d.Cantidad * d.PrecioUnitario);

        var montoItbis = Math.Round(
            subtotal * model.PorcentajeItbis / 100m, 2);

        var total = subtotal + montoItbis;

        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var compra = new Compra
            {
                ProveedorId = model.ProveedorId,
                NumeroCompra = numeroCompra,
                NumeroDocumento = model.NumeroDocumento?.Trim(),
                FechaCompra = model.FechaCompra,
                Subtotal = subtotal,
                PorcentajeItbis = model.PorcentajeItbis,
                MontoItbis = montoItbis,
                Total = total,
                Observacion = model.Observacion?.Trim(),
                Estado = "Completada",
                FechaRegistro = DateTime.UtcNow
            };

            _context.Compras.Add(compra);

            foreach (var detalleModel in model.Detalles)
            {
                var producto = productos[detalleModel.ProductoId];

                var detalle = new DetalleCompra
                {
                    Compra = compra,
                    ProductoId = producto.Id,
                    Cantidad = detalleModel.Cantidad,
                    PrecioUnitario = detalleModel.PrecioUnitario,
                    Subtotal = detalleModel.Cantidad *
                               detalleModel.PrecioUnitario
                };

                _context.DetallesCompra.Add(detalle);

                // AUMENTAR EXISTENCIAS
                producto.Stock += detalleModel.Cantidad;

                // ACTUALIZAR COSTO DE COMPRA
                producto.PrecioCompra =
                    detalleModel.PrecioUnitario;

                // REGISTRAR EN EL HISTORIAL DEL INVENTARIO
                _context.MovimientosInventario.Add(
                    new MovimientoInventario
                    {
                        ProductoId = producto.Id,
                        Tipo = "Entrada",
                        Cantidad = detalleModel.Cantidad,
                        Fecha = DateTime.UtcNow,
                        Observacion =
                            $"Compra {numeroCompra}"
                    });
            }

            await _context.SaveChangesAsync();

            await transaccion.CommitAsync();

            TempData["MensajeExito"] =
                "La compra se registró correctamente y el inventario fue actualizado.";

            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaccion.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "Ocurrió un error al registrar la compra. No se guardaron los cambios.");

            await CargarListas();

            return View(model);
        }
    }

    // CARGAR PROVEEDORES Y PRODUCTOS
    private async Task CargarListas()
    {
        ViewBag.Proveedores = new SelectList(
            await _context.Proveedores
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync(),
            "Id",
            "Nombre");

        ViewBag.Productos = await _context.Productos
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new
            {
                p.Id,
                p.Nombre,
                p.Categoria,
                p.PrecioCompra,
                p.Stock
            })
            .ToListAsync();
    }
}
