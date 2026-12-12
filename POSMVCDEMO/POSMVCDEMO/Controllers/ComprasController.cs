using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize(Roles = "Administrador")]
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

    // DETALLE DE UNA COMPRA
    public async Task<IActionResult> Details(int id)
    {
        var compra = await _context.Compras
            .AsNoTracking()
            .Include(c => c.Proveedor)
            .Include(c => c.Detalles)
                .ThenInclude(d => d.Producto)
            .Include(c => c.CuentaPorPagar)
                .ThenInclude(cp => cp!.Abonos)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null)
        {
            return NotFound();
        }

        return View(compra);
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

            // ITBIS
            AplicaItbis = compra.AplicaItbis,
            PorcentajeItbis = compra.PorcentajeItbis,

            Observacion = compra.Observacion,
            CondicionPago = compra.CondicionPago,
            FechaVencimiento = compra.FechaVencimiento,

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
            .Include(c => c.CuentaPorPagar)
                .ThenInclude(cp => cp!.Abonos)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null)
        {
            return NotFound();
        }

        // VALIDAR CONDICIÓN DE PAGO
        if (model.CondicionPago != "Contado" &&
            model.CondicionPago != "Credito")
        {
            ModelState.AddModelError(
                nameof(model.CondicionPago),
                "La condición de pago no es válida.");
        }

        if (model.CondicionPago == "Credito")
        {
            if (!model.FechaVencimiento.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.FechaVencimiento),
                    "Debe indicar la fecha de vencimiento.");
            }
            else if (model.FechaVencimiento.Value.Date < model.FechaCompra.Date)
            {
                ModelState.AddModelError(
                    nameof(model.FechaVencimiento),
                    "La fecha de vencimiento no puede ser anterior a la fecha de compra.");
            }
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
            .Where(productoId => productoId > 0)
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

        // CALCULAR ITBIS SEGÚN LA OPCIÓN SELECCIONADA
        var porcentajeItbis = model.AplicaItbis ? 18m : 0m;

        var montoItbis = Math.Round(
            subtotal * porcentajeItbis / 100m, 2);

        var total = subtotal + montoItbis;

        // VALIDAR QUE NO SE ELIMINE UNA DEUDA CON ABONOS
        var cuentaExistente = compra.CuentaPorPagar;

        if (model.CondicionPago == "Contado" &&
            cuentaExistente != null &&
            cuentaExistente.Abonos.Any())
        {
            ModelState.AddModelError(
                nameof(model.CondicionPago),
                "No se puede cambiar a Contado porque esta cuenta ya tiene abonos registrados.");
        }

        // VALIDAR QUE EL TOTAL NO SEA MENOR A LOS ABONOS
        if (model.CondicionPago == "Credito" &&
            cuentaExistente != null)
        {
            var totalAbonado = cuentaExistente.Abonos.Sum(a => a.Monto);

            if (total < totalAbonado)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El total de la compra no puede ser menor que los abonos ya registrados.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarListasEdicion(compra.Id, model.ProveedorId);
            return View(model);
        }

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

            // GUARDAR CONFIGURACIÓN DEL ITBIS
            compra.AplicaItbis = model.AplicaItbis;
            compra.PorcentajeItbis = porcentajeItbis;
            compra.MontoItbis = montoItbis;

            compra.Total = total;
            compra.Observacion = model.Observacion?.Trim();
            compra.CondicionPago = model.CondicionPago;
            compra.FechaVencimiento = model.CondicionPago == "Credito"
                ? model.FechaVencimiento
                : null;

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
                        CompraId = compra.Id,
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

            // ACTUALIZAR O CREAR LA CUENTA POR PAGAR
            if (model.CondicionPago == "Credito")
            {
                if (cuentaExistente == null)
                {
                    cuentaExistente = new CuentaPorPagar
                    {
                        CompraId = compra.Id,
                        ProveedorId = compra.ProveedorId,
                        MontoOriginal = total,
                        SaldoPendiente = total,
                        FechaEmision = compra.FechaCompra,
                        FechaVencimiento = model.FechaVencimiento!.Value,
                        Estado = "Pendiente"
                    };

                    _context.CuentasPorPagar.Add(cuentaExistente);
                }
                else
                {
                    var totalAbonado = cuentaExistente.Abonos.Sum(a => a.Monto);

                    cuentaExistente.ProveedorId = compra.ProveedorId;
                    cuentaExistente.MontoOriginal = total;
                    cuentaExistente.SaldoPendiente = total - totalAbonado;
                    cuentaExistente.FechaEmision = compra.FechaCompra;
                    cuentaExistente.FechaVencimiento = model.FechaVencimiento!.Value;

                    cuentaExistente.Estado =
                        cuentaExistente.SaldoPendiente <= 0
                            ? "Pagada"
                            : cuentaExistente.FechaVencimiento.Date < DateTime.Today
                                ? "Vencida"
                                : "Pendiente";
                }
            }
            else if (cuentaExistente != null)
            {
                // SOLO SE ELIMINA SI NO TIENE ABONOS
                _context.CuentasPorPagar.Remove(cuentaExistente);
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
            NumeroCompra = await GenerarNumeroCompraAsync(),
            FechaCompra = DateTime.Today,

            // ITBIS ACTIVADO POR DEFECTO
            AplicaItbis = true,
            PorcentajeItbis = 18m,

            CondicionPago = "Contado",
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
        model.NumeroCompra = await GenerarNumeroCompraAsync();
        ModelState.Remove(nameof(model.NumeroCompra));

        // VALIDAR CONDICIÓN DE PAGO
        if (model.CondicionPago != "Contado" &&
            model.CondicionPago != "Credito")
        {
            ModelState.AddModelError(
                nameof(model.CondicionPago),
                "La condición de pago no es válida.");
        }

        if (model.CondicionPago == "Credito")
        {
            if (!model.FechaVencimiento.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.FechaVencimiento),
                    "Debe indicar la fecha de vencimiento.");
            }
            else if (model.FechaVencimiento.Value.Date < model.FechaCompra.Date)
            {
                ModelState.AddModelError(
                    nameof(model.FechaVencimiento),
                    "La fecha de vencimiento no puede ser anterior a la fecha de compra.");
            }
        }

        model.Detalles ??= new List<DetalleCompraViewModel>();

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

        // NORMALIZAR COSTOS
        foreach (var detalle in model.Detalles)
        {
            detalle.PrecioUnitario = Math.Round(
                detalle.PrecioUnitario,
                2,
                MidpointRounding.AwayFromZero);
        }

        var subtotal = model.Detalles.Sum(d =>
            d.Cantidad * d.PrecioUnitario);

        // CALCULAR ITBIS SEGÚN LA OPCIÓN SELECCIONADA
        var porcentajeItbis = model.AplicaItbis ? 18m : 0m;

        var montoItbis = Math.Round(
            subtotal * porcentajeItbis / 100m, 2);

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

                // GUARDAR CONFIGURACIÓN DEL ITBIS
                AplicaItbis = model.AplicaItbis,
                PorcentajeItbis = porcentajeItbis,
                MontoItbis = montoItbis,

                Total = total,
                Observacion = model.Observacion?.Trim(),
                Estado = "Completada",
                FechaRegistro = DateTime.UtcNow,
                CondicionPago = model.CondicionPago,
                FechaVencimiento = model.CondicionPago == "Credito"
                    ? model.FechaVencimiento
                    : null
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
                        Compra = compra,
                        Tipo = "Entrada",
                        Cantidad = detalleModel.Cantidad,
                        Fecha = DateTime.UtcNow,
                        Observacion = $"Compra {numeroCompra}"
                    });
            }

            // PRIMERO GUARDAR LA COMPRA PARA OBTENER SU ID
            await _context.SaveChangesAsync();

            // CREAR CUENTA POR PAGAR SI ES A CRÉDITO
            if (compra.CondicionPago == "Credito")
            {
                var cuentaPorPagar = new CuentaPorPagar
                {
                    CompraId = compra.Id,
                    ProveedorId = compra.ProveedorId,
                    MontoOriginal = compra.Total,
                    SaldoPendiente = compra.Total,
                    FechaEmision = compra.FechaCompra,
                    FechaVencimiento = compra.FechaVencimiento!.Value,
                    Estado = "Pendiente"
                };

                _context.CuentasPorPagar.Add(cuentaPorPagar);

                await _context.SaveChangesAsync();
            }

            await transaccion.CommitAsync();

            TempData["MensajeExito"] =
                compra.CondicionPago == "Credito"
                    ? "La compra se registró correctamente y se creó su cuenta por pagar."
                    : "La compra se registró correctamente y el inventario fue actualizado.";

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

    // GENERAR NÚMERO CONSECUTIVO DE COMPRA
    private async Task<string> GenerarNumeroCompraAsync()
    {
        const string prefijo = "COMP-";

        var numerosExistentes = await _context.Compras
            .AsNoTracking()
            .Where(c => c.NumeroCompra.StartsWith(prefijo))
            .Select(c => c.NumeroCompra)
            .ToListAsync();

        var ultimoNumero = numerosExistentes
            .Select(numero =>
            {
                var parteNumerica = numero.Substring(prefijo.Length);

                return int.TryParse(parteNumerica, out var valor)
                    ? valor
                    : 0;
            })
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefijo}{ultimoNumero + 1:000000}";
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SincronizarCuentasPorPagar()
    {
        using var transaccion = await _context.Database.BeginTransactionAsync();

        try
        {
            var comprasCredito = await _context.Compras
                .Where(c => c.CondicionPago == "Credito")
                .Where(c => !_context.CuentasPorPagar
                    .Any(cp => cp.CompraId == c.Id))
                .ToListAsync();

            int creadas = 0;
            int omitidas = 0;

            foreach (var compra in comprasCredito)
            {
                // No crear deudas sin fecha de vencimiento o sin importe.
                if (!compra.FechaVencimiento.HasValue || compra.Total <= 0)
                {
                    omitidas++;
                    continue;
                }

                var cuenta = new CuentaPorPagar
                {
                    CompraId = compra.Id,
                    ProveedorId = compra.ProveedorId,
                    MontoOriginal = compra.Total,
                    SaldoPendiente = compra.Total,
                    FechaEmision = compra.FechaCompra,
                    FechaVencimiento = compra.FechaVencimiento.Value,
                    Estado = compra.FechaVencimiento.Value.Date < DateTime.Today
                        ? "Vencida"
                        : "Pendiente"
                };

                _context.CuentasPorPagar.Add(cuenta);
                creadas++;
            }

            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            TempData["Mensaje"] =
                $"Sincronización completada. Cuentas creadas: {creadas}. " +
                $"Compras omitidas por falta de fecha de vencimiento o importe: {omitidas}.";

            return RedirectToAction("Index", "CuentasPorPagar");
        }
        catch
        {
            await transaccion.RollbackAsync();

            TempData["Error"] =
                "No se pudo completar la sincronización de las cuentas por pagar.";

            return RedirectToAction("Index", "CuentasPorPagar");
        }
    }
}
