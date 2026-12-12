
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models;
using PuntoVenta.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace PuntoVenta.Controllers;

[Authorize]
public class VentasController : Controller
{
    private readonly ApplicationDbContext _context;

    public VentasController(ApplicationDbContext context)
    {
        _context = context;
    }

    // HISTORIAL DE VENTAS
    // ADMINISTRADOR Y EMPLEADO
    public async Task<IActionResult> Index(
        string? buscar,
        DateTime? desde,
        DateTime? hasta,
        string? condicion)
    {
        var consulta = _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Vendedor)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(v =>
                v.NumeroVenta.Contains(buscar) ||
                (v.Cliente != null &&
                 v.Cliente.Nombre.Contains(buscar)));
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

        var ventas = await consulta
            .OrderByDescending(v => v.FechaVenta)
            .ToListAsync();

        ViewBag.Buscar = buscar;
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
        ViewBag.Condicion = condicion;

        return View(ventas);
    }

    // FORMULARIO PARA NUEVA VENTA
    // ADMINISTRADOR Y EMPLEADO
    [Authorize(Roles = "Administrador,Empleado")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await CargarListas();

        return View(new VentaViewModel());
    }

    // REGISTRAR VENTA
    // ADMINISTRADOR Y EMPLEADO
    [Authorize(Roles = "Administrador,Empleado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VentaViewModel model)
    {
        model.Detalles ??= new List<DetalleVentaViewModel>();

        // VALIDAR CLIENTE
        if (model.ClienteId <= 0 ||
            !await _context.Clientes.AnyAsync(c =>
                c.Id == model.ClienteId && c.Activo))
        {
            ModelState.AddModelError(
                nameof(model.ClienteId),
                "Debe seleccionar un cliente activo.");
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
                "Seleccione un método de pago válido.");
        }

        // VALIDAR VENDEDOR
        if (!model.VendedorId.HasValue ||
            !await _context.Vendedores.AnyAsync(v =>
                v.Id == model.VendedorId.Value && v.Activo))
        {
            ModelState.AddModelError(
                nameof(model.VendedorId),
                "Debe seleccionar un vendedor activo.");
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
                "Seleccione una condición de venta válida.");
        }

        DateTime fechaVenta = DateTime.Now;
        DateTime? fechaVencimiento = null;

        // VALIDAR CRÉDITO
        if (model.CondicionVenta == "Credito")
        {
            int[] plazosPermitidos = { 30, 45, 60 };

            if (!model.PlazoCreditoDias.HasValue ||
                !plazosPermitidos.Contains(model.PlazoCreditoDias.Value))
            {
                ModelState.AddModelError(
                    nameof(model.PlazoCreditoDias),
                    "Seleccione un plazo válido: 30, 45 o 60 días.");
            }
            else
            {
                fechaVencimiento =
                    fechaVenta.Date.AddDays(model.PlazoCreditoDias.Value);
            }

            model.FechaVencimiento = null;
        }
        else if (model.CondicionVenta == "Consignacion")
        {
            model.PlazoCreditoDias = null;

            if (!model.FechaVencimiento.HasValue ||
                model.FechaVencimiento.Value.Date < fechaVenta.Date)
            {
                ModelState.AddModelError(
                    nameof(model.FechaVencimiento),
                    "Seleccione una fecha de vencimiento válida.");
            }
            else
            {
                fechaVencimiento =
                    model.FechaVencimiento.Value.Date;
            }
        }
        else
        {
            model.PlazoCreditoDias = null;
            model.FechaVencimiento = null;
        }

        // VALIDAR DETALLES
        if (!model.Detalles.Any() ||
            model.Detalles.Any(d =>
                d.ProductoId <= 0 || d.Cantidad <= 0))
        {
            ModelState.AddModelError(
                "",
                "Agregue productos y cantidades válidas.");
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

        var productos = await _context.Productos
            .Where(p => idsProductos.Contains(p.Id))
            .ToListAsync();

        if (productos.Count != idsProductos.Count)
        {
            ModelState.AddModelError(
                "",
                "Uno o más productos no existen.");

            await CargarListas();

            return View(model);
        }

        // VALIDAR EXISTENCIAS
        foreach (var detalle in cantidades)
        {
            var producto = productos.First(
                p => p.Id == detalle.ProductoId);

            if (!producto.Activo)
            {
                ModelState.AddModelError(
                    "",
                    $"El producto {producto.Nombre} está inactivo.");
            }
            else if (producto.Stock < detalle.Cantidad)
            {
                ModelState.AddModelError(
                    "",
                    $"Existencias insuficientes para {producto.Nombre}. " +
                    $"Disponibles: {producto.Stock}.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarListas();

            return View(model);
        }

        // CALCULAR SUBTOTAL
        decimal subtotal = cantidades.Sum(d =>
        {
            var producto = productos.First(
                p => p.Id == d.ProductoId);

            return producto.PrecioVenta * d.Cantidad;
        });

        subtotal = Math.Round(subtotal, 2);

        // CALCULAR ITBIS
        decimal porcentajeItbis = model.AplicaItbis ? 18m : 0m;

        decimal montoItbis = Math.Round(
            subtotal * porcentajeItbis / 100m, 2);

        decimal total = subtotal + montoItbis;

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
                VendedorId = model.VendedorId,
                FechaVenta = fechaVenta,
                FechaVencimiento = fechaVencimiento,
                Subtotal = subtotal,
                AplicaItbis = model.AplicaItbis,
                PorcentajeItbis = porcentajeItbis,
                MontoItbis = montoItbis,
                Total = total,
                MetodoPago = model.MetodoPago,
                CondicionVenta = model.CondicionVenta,
                PlazoCreditoDias = model.PlazoCreditoDias,
                Observacion = model.Observacion,
                Estado = "Completada"
            };

            // CREAR DETALLES Y DESCONTAR INVENTARIO
            foreach (var detalle in cantidades)
            {
                var producto = productos.First(
                    p => p.Id == detalle.ProductoId);

                decimal importe = Math.Round(
                    producto.PrecioVenta * detalle.Cantidad, 2);

                venta.Detalles.Add(new DetalleVentas
                {
                    ProductoId = producto.Id,
                    Cantidad = detalle.Cantidad,
                    PrecioUnitario = producto.PrecioVenta,
                    CostoUnitario = producto.PrecioCompra,
                    Subtotal = importe
                });

                producto.Stock -= detalle.Cantidad;
            }

            _context.Ventas.Add(venta);

            await _context.SaveChangesAsync();

            // GENERAR COMISIÓN AUTOMÁTICA PARA VENTAS DE CONTADO
            if (venta.CondicionVenta == "Contado" &&
                venta.VendedorId.HasValue)
            {
                var vendedor = await _context.Vendedores
                    .FirstOrDefaultAsync(v =>
                        v.Id == venta.VendedorId.Value);

                if (vendedor != null)
                {
                    // CALCULAR EL COSTO HISTÓRICO TOTAL
                    decimal costoTotal = venta.Detalles.Sum(d =>
                        d.Cantidad * (d.CostoUnitario ?? 0m));

                    // CALCULAR GANANCIA SIN ITBIS
                    decimal gananciaComisionable = Math.Round(
                        venta.Subtotal - costoTotal, 2);

                    // GENERAR COMISIÓN SI EXISTE GANANCIA
                    if (gananciaComisionable > 0 &&
                        vendedor.PorcentajeComision > 0)
                    {
                        decimal montoComision = Math.Round(
                            gananciaComisionable *
                            vendedor.PorcentajeComision / 100m, 2);

                        var comision = new ComisionVendedor
                        {
                            VendedorId = vendedor.Id,
                            VentaId = venta.Id,
                            AbonoVentaId = null,
                            FechaGeneracion = DateTime.Now,

                            MontoCobrado = venta.Total,
                            MontoSinItbis = venta.Subtotal,
                            CostoProporcional = costoTotal,
                            GananciaComisionable = gananciaComisionable,

                            PorcentajeAplicado = vendedor.PorcentajeComision,
                            MontoComision = montoComision,

                            Estado = "Pendiente"
                        };

                        _context.ComisionesVendedores.Add(comision);

                        await _context.SaveChangesAsync();
                    }
                }
            }

            // CONFIRMAR LA TRANSACCIÓN
            await transaccion.CommitAsync();

            TempData["MensajeExito"] =
                "La venta se registró correctamente.";

            return RedirectToAction(
                nameof(Details),
                new { id = venta.Id });
        }
        catch
        {
            await transaccion.RollbackAsync();

            _context.ChangeTracker.Clear();

            ModelState.AddModelError(
                "",
                "No fue posible registrar la venta.");

            await CargarListas();

            return View(model);
        }
    }

    // EDITAR VENTA - MOSTRAR FORMULARIO
    // SOLO ADMINISTRADOR
    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var venta = await _context.Ventas
            .Include(v => v.Detalles)
            .Include(v => v.Abonos)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null)
            return NotFound();

        if (venta.Estado != "Completada")
        {
            TempData["MensajeError"] =
                "Solo se pueden editar ventas completadas.";

            return RedirectToAction(
                nameof(Details),
                new { id = venta.Id });
        }

        // PROTEGER VENTAS CON ABONOS O COMISIONES
        bool tieneComisiones = await _context.ComisionesVendedores
            .AnyAsync(c => c.VentaId == venta.Id);

        if (venta.Abonos.Any() || tieneComisiones)
        {
            TempData["MensajeError"] =
                "Esta venta no se puede editar porque ya tiene abonos " +
                "o comisiones generadas. El historial debe conservarse.";

            return RedirectToAction(
                nameof(Details),
                new { id = venta.Id });
        }

        var model = new VentaViewModel
        {
            ClienteId = venta.ClienteId,
            VendedorId = venta.VendedorId,
            MetodoPago = venta.MetodoPago,
            CondicionVenta = venta.CondicionVenta,
            PlazoCreditoDias = venta.PlazoCreditoDias,
            AplicaItbis = venta.AplicaItbis,
            FechaVencimiento = venta.FechaVencimiento,
            Observacion = venta.Observacion,

            Detalles = venta.Detalles.Select(d =>
                new DetalleVentaViewModel
                {
                    ProductoId = d.ProductoId,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Subtotal = d.Subtotal
                }).ToList()
        };

        decimal totalAbonado = venta.Abonos.Sum(a => a.Monto);

        await CargarDatosVistaEdicion(venta, totalAbonado);

        return View(model);
    }

    // EDITAR VENTA - GUARDAR CAMBIOS
    // SOLO ADMINISTRADOR
    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        VentaViewModel model)
    {
        model.Detalles ??= new List<DetalleVentaViewModel>();

        var venta = await _context.Ventas
            .Include(v => v.Detalles)
            .Include(v => v.Abonos)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null)
            return NotFound();

        if (venta.Estado != "Completada")
        {
            TempData["MensajeError"] =
                "Solo se pueden editar ventas completadas.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        // PROTEGER VENTAS CON ABONOS O COMISIONES
        bool tieneComisiones = await _context.ComisionesVendedores
            .AnyAsync(c => c.VentaId == venta.Id);

        if (venta.Abonos.Any() || tieneComisiones)
        {
            TempData["MensajeError"] =
                "Esta venta no se puede editar porque ya tiene abonos " +
                "o comisiones generadas. El historial debe conservarse.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        decimal totalAbonado = venta.Abonos.Sum(a => a.Monto);

        // VALIDAR CLIENTE
        // Permitir conservar el cliente original aunque esté inactivo.
        if (model.ClienteId <= 0 ||
            !await _context.Clientes.AnyAsync(c =>
                c.Id == model.ClienteId &&
                (c.Activo || c.Id == venta.ClienteId)))
        {
            ModelState.AddModelError(
                nameof(model.ClienteId),
                "Seleccione un cliente activo.");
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
                "Seleccione un método de pago válido.");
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
                "Seleccione una condición de venta válida.");
        }

        DateTime? fechaVencimiento = null;

        // VALIDAR CRÉDITO
        if (model.CondicionVenta == "Credito")
        {
            int[] plazosPermitidos = { 30, 45, 60 };

            if (!model.PlazoCreditoDias.HasValue ||
                !plazosPermitidos.Contains(model.PlazoCreditoDias.Value))
            {
                ModelState.AddModelError(
                    nameof(model.PlazoCreditoDias),
                    "Seleccione un plazo válido: 30, 45 o 60 días.");
            }
            else
            {
                fechaVencimiento = venta.FechaVenta.Date.AddDays(
                    model.PlazoCreditoDias.Value);
            }

            model.FechaVencimiento = null;
        }
        else if (model.CondicionVenta == "Consignacion")
        {
            model.PlazoCreditoDias = null;

            if (!model.FechaVencimiento.HasValue ||
                model.FechaVencimiento.Value.Date <
                venta.FechaVenta.Date)
            {
                ModelState.AddModelError(
                    nameof(model.FechaVencimiento),
                    "Seleccione una fecha de vencimiento válida.");
            }
            else
            {
                fechaVencimiento =
                    model.FechaVencimiento.Value.Date;
            }
        }
        else
        {
            model.PlazoCreditoDias = null;
            model.FechaVencimiento = null;
        }

        // VALIDAR PRODUCTOS, CANTIDADES Y PRECIOS
        if (!model.Detalles.Any() ||
            model.Detalles.Any(d =>
                d.ProductoId <= 0 ||
                d.Cantidad <= 0 ||
                d.PrecioUnitario <= 0))
        {
            ModelState.AddModelError(
                "",
                "Agregue productos con cantidades y precios válidos.");
        }

        if (!ModelState.IsValid)
        {
            await CargarDatosVistaEdicion(venta, totalAbonado);

            return View(model);
        }

        // AGRUPAR PRODUCTOS REPETIDOS
        var cantidades = model.Detalles
            .GroupBy(d => d.ProductoId)
            .Select(g => new
            {
                ProductoId = g.Key,
                Cantidad = g.Sum(d => d.Cantidad),
                PrecioUnitario = g.First().PrecioUnitario
            })
            .ToList();

        var idsProductos = cantidades
            .Select(d => d.ProductoId)
            .ToList();

        var productos = await _context.Productos
            .Where(p => idsProductos.Contains(p.Id))
            .ToListAsync();

        if (productos.Count != idsProductos.Count)
        {
            ModelState.AddModelError(
                "",
                "Uno o más productos no existen.");

            await CargarDatosVistaEdicion(venta, totalAbonado);

            return View(model);
        }

        // VALIDAR EXISTENCIAS Y ESTADO DE LOS PRODUCTOS
        foreach (var detalle in cantidades)
        {
            var producto = productos.First(
                p => p.Id == detalle.ProductoId);

            int cantidadAnterior = venta.Detalles
                .Where(d => d.ProductoId == detalle.ProductoId)
                .Sum(d => d.Cantidad);

            int stockDisponible =
                producto.Stock + cantidadAnterior;

            // No permitir agregar productos inactivos.
            if (!producto.Activo && cantidadAnterior == 0)
            {
                ModelState.AddModelError(
                    "",
                    $"El producto {producto.Nombre} está inactivo.");
            }
            // Un producto inactivo que ya estaba en la venta
            // solamente puede conservarse o reducirse.
            else if (!producto.Activo &&
                     detalle.Cantidad > cantidadAnterior)
            {
                ModelState.AddModelError(
                    "",
                    $"No puede aumentar la cantidad de {producto.Nombre} " +
                    "porque el producto está inactivo.");
            }
            else if (stockDisponible < detalle.Cantidad)
            {
                ModelState.AddModelError(
                    "",
                    $"Existencias insuficientes para {producto.Nombre}. " +
                    $"Disponibles para esta edición: {stockDisponible}.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarDatosVistaEdicion(venta, totalAbonado);

            return View(model);
        }

        // CALCULAR SUBTOTAL
        decimal subtotal = 0m;

        foreach (var detalle in cantidades)
        {
            subtotal += Math.Round(
                detalle.PrecioUnitario * detalle.Cantidad, 2);
        }

        subtotal = Math.Round(subtotal, 2);

        // CALCULAR ITBIS
        decimal porcentajeItbis = model.AplicaItbis ? 18m : 0m;

        decimal montoItbis = Math.Round(
            subtotal * porcentajeItbis / 100m, 2);

        decimal total = subtotal + montoItbis;

        // PROTEGER LOS ABONOS REGISTRADOS
        if (total < totalAbonado)
        {
            ModelState.AddModelError(
                "",
                $"El nuevo total ({total:N2}) no puede ser inferior " +
                $"a los abonos registrados ({totalAbonado:N2}).");

            await CargarDatosVistaEdicion(venta, totalAbonado);

            return View(model);
        }

        // GUARDAR LOS COSTOS HISTÓRICOS ANTES DE RETIRAR LOS DETALLES
        var costosHistoricos = venta.Detalles
            .GroupBy(d => d.ProductoId)
            .ToDictionary(
                g => g.Key,
                g => g.First().CostoUnitario
            );

        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // DEVOLVER AL INVENTARIO LAS CANTIDADES ANTERIORES
            foreach (var detalleAnterior in venta.Detalles)
            {
                var producto = productos.FirstOrDefault(
                    p => p.Id == detalleAnterior.ProductoId);

                if (producto == null)
                {
                    producto = await _context.Productos
                        .FirstAsync(p =>
                            p.Id == detalleAnterior.ProductoId);
                }

                producto.Stock += detalleAnterior.Cantidad;

                _context.MovimientosInventario.Add(
                    new MovimientoInventario
                    {
                        ProductoId = producto.Id,
                        Tipo = "Entrada",
                        Cantidad = detalleAnterior.Cantidad,
                        Fecha = DateTime.Now,
                        Observacion =
                            $"Devolución por edición de venta {venta.NumeroVenta}."
                    });
            }

            // RETIRAR LOS DETALLES ANTERIORES
            _context.DetallesVenta.RemoveRange(venta.Detalles);

            // ACTUALIZAR CABECERA SIN CAMBIAR NÚMERO NI FECHA ORIGINAL
            venta.ClienteId = model.ClienteId;
            venta.FechaVencimiento = fechaVencimiento;
            venta.Subtotal = subtotal;
            venta.AplicaItbis = model.AplicaItbis;
            venta.PorcentajeItbis = porcentajeItbis;
            venta.MontoItbis = montoItbis;
            venta.Total = total;
            venta.MetodoPago = model.MetodoPago;
            venta.CondicionVenta = model.CondicionVenta;
            venta.PlazoCreditoDias = model.PlazoCreditoDias;
            venta.Observacion = model.Observacion;

            // CREAR LOS NUEVOS DETALLES Y DESCONTAR INVENTARIO
            foreach (var detalle in cantidades)
            {
                var producto = productos.First(
                    p => p.Id == detalle.ProductoId);

                // RECUPERAR COSTO HISTÓRICO DEL PRODUCTO
                decimal costoHistorico =
                    costosHistoricos.TryGetValue(
                        detalle.ProductoId,
                        out var costo) &&
                    costo.HasValue
                        ? costo.Value
                        : producto.PrecioCompra;

                decimal importe = Math.Round(
                    detalle.PrecioUnitario * detalle.Cantidad, 2);

                producto.Stock -= detalle.Cantidad;

                venta.Detalles.Add(new DetalleVentas
                {
                    ProductoId = producto.Id,
                    Cantidad = detalle.Cantidad,
                    PrecioUnitario = detalle.PrecioUnitario,
                    CostoUnitario = costoHistorico,
                    Subtotal = importe
                });

                _context.MovimientosInventario.Add(
                    new MovimientoInventario
                    {
                        ProductoId = producto.Id,
                        Tipo = "Salida",
                        Cantidad = detalle.Cantidad,
                        Fecha = DateTime.Now,
                        Observacion =
                            $"Salida por edición de venta {venta.NumeroVenta}."
                    });
            }

            // GUARDAR LA VENTA Y SUS DETALLES
            await _context.SaveChangesAsync();

            // GENERAR COMISIÓN AUTOMÁTICA PARA VENTAS DE CONTADO
            if (venta.CondicionVenta == "Contado" &&
                venta.VendedorId.HasValue)
            {
                var vendedor = await _context.Vendedores
                    .FirstOrDefaultAsync(v =>
                        v.Id == venta.VendedorId.Value);

                if (vendedor != null)
                {
                    // CALCULAR EL COSTO HISTÓRICO TOTAL
                    decimal costoTotal = venta.Detalles.Sum(d =>
                        d.Cantidad * (d.CostoUnitario ?? 0m));

                    // CALCULAR GANANCIA SIN ITBIS
                    decimal gananciaComisionable = Math.Round(
                        venta.Subtotal - costoTotal, 2);

                    // GENERAR COMISIÓN SI EXISTE GANANCIA
                    if (gananciaComisionable > 0 &&
                        vendedor.PorcentajeComision > 0)
                    {
                        decimal montoComision = Math.Round(
                            gananciaComisionable *
                            vendedor.PorcentajeComision / 100m, 2);

                        var comision = new ComisionVendedor
                        {
                            VendedorId = vendedor.Id,
                            VentaId = venta.Id,
                            AbonoVentaId = null,
                            FechaGeneracion = DateTime.Now,

                            MontoCobrado = venta.Total,
                            MontoSinItbis = venta.Subtotal,
                            CostoProporcional = costoTotal,
                            GananciaComisionable = gananciaComisionable,

                            PorcentajeAplicado = vendedor.PorcentajeComision,
                            MontoComision = montoComision,

                            Estado = "Pendiente"
                        };

                        _context.ComisionesVendedores.Add(comision);

                        await _context.SaveChangesAsync();
                    }
                }
            }

            // CONFIRMAR LA TRANSACCIÓN
            await transaccion.CommitAsync();

            TempData["MensajeExito"] =
                "La venta se actualizó correctamente.";

            return RedirectToAction(
                nameof(Details),
                new { id = venta.Id });
        }
        catch
        {
            await transaccion.RollbackAsync();

            // LIMPIAR EL ESTADO DEL CONTEXTO DESPUÉS DEL ROLLBACK
            _context.ChangeTracker.Clear();

            ModelState.AddModelError(
                "",
                "No fue posible actualizar la venta. " +
                "No se guardaron los cambios.");

            // RECARGAR LA VENTA DESDE LA BASE DE DATOS
            var ventaRecargada = await _context.Ventas
                .Include(v => v.Detalles)
                .Include(v => v.Abonos)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (ventaRecargada == null)
                return NotFound();

            await CargarDatosVistaEdicion(
                ventaRecargada,
                totalAbonado);

            return View(model);
        }
    }

    // DETALLES DE UNA VENTA
    // ADMINISTRADOR Y EMPLEADO
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var venta = await _context.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Vendedor)
            .Include(v => v.Detalles)
                .ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (venta == null)
            return NotFound();

        return View(venta);
    }

    // CARGAR CLIENTES, PRODUCTOS Y VENDEDORES PARA CREAR
    private async Task CargarListas(int? vendedorSeleccionado = null)
    {
        var clientes = await _context.Clientes
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        var productos = await _context.Productos
            .Where(p => p.Activo && p.Stock > 0)
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        var vendedores = await _context.Vendedores
            .Where(v => v.Activo)
            .OrderBy(v => v.Nombre)
            .ToListAsync();

        ViewBag.Clientes = new SelectList(
            clientes,
            "Id",
            "NombreCompleto");

        ViewBag.Productos = new SelectList(
            productos,
            "Id",
            "Nombre");

        ViewBag.ProductosDatos = productos;

        ViewBag.Vendedores = new SelectList(
            vendedores,
            "Id",
            "Nombre",
            vendedorSeleccionado);
    }

    // CARGAR CLIENTES, PRODUCTOS Y VENDEDORES PARA EDITAR
    private async Task CargarListasEdicion(Ventas venta)
    {
        var clientes = await _context.Clientes
            .Where(c => c.Activo || c.Id == venta.ClienteId)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

        var idsProductosVenta = venta.Detalles
            .Select(d => d.ProductoId)
            .Distinct()
            .ToList();

        var productos = await _context.Productos
            .Where(p =>
                (p.Activo && p.Stock > 0) ||
                idsProductosVenta.Contains(p.Id))
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        var vendedores = await _context.Vendedores
            .Where(v => v.Activo || v.Id == venta.VendedorId)
            .OrderBy(v => v.Nombre)
            .ToListAsync();

        ViewBag.Clientes = new SelectList(
            clientes,
            "Id",
            "NombreCompleto",
            venta.ClienteId);

        ViewBag.Productos = new SelectList(
            productos,
            "Id",
            "Nombre");

        ViewBag.ProductosDatos = productos;

        ViewBag.Vendedores = new SelectList(
            vendedores,
            "Id",
            "Nombre",
            venta.VendedorId);
    }

    // PREPARAR DATOS PARA LA VISTA DE EDICIÓN
    private async Task CargarDatosVistaEdicion(
        Ventas venta,
        decimal totalAbonado)
    {
        await CargarListasEdicion(venta);

        ViewBag.VentaId = venta.Id;
        ViewBag.NumeroVenta = venta.NumeroVenta;
        ViewBag.FechaVenta = venta.FechaVenta;
        ViewBag.TotalVenta = venta.Total;
        ViewBag.TotalAbonado = totalAbonado;
    }
}
