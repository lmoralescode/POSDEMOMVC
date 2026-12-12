using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models.ViewModels;
using static PuntoVenta.Models.ViewModels.HistorialVentaClienteViewModel;

namespace PuntoVenta.Controllers;

[Authorize]
public class HistorialClientesController : Controller
{
    private readonly ApplicationDbContext _context;

    public HistorialClientesController(ApplicationDbContext context)
    {
        _context = context;
    }


    // BUSCAR CLIENTES PARA CONSULTAR SU HISTORIAL
    public async Task<IActionResult> Index(string? buscar)
    {
        var consulta = _context.Clientes
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(c =>
                (c.CodigoCliente != null &&
                 c.CodigoCliente.Contains(buscar)) ||
                c.Nombre.Contains(buscar) ||
                c.Apellidos.Contains(buscar) ||
                (c.Cedula != null && c.Cedula.Contains(buscar)) ||
                (c.RNC != null && c.RNC.Contains(buscar)));
        }

        ViewBag.Buscar = buscar;

        var clientes = await consulta
            .OrderBy(c => c.Nombre)
            .ThenBy(c => c.Apellidos)
            .Select(c => new HistorialClienteListadoItemViewModel
            {
                Id = c.Id,
                CodigoCliente = c.CodigoCliente ?? string.Empty,
                NombreCompleto = c.Nombre + " " + c.Apellidos,
                Cedula = c.Cedula,
                Telefono = c.Telefono,
                Activo = c.Activo,

                CantidadVentas = _context.Ventas
                    .Count(v => v.ClienteId == c.Id)
            })
            .ToListAsync();

        var model = new HistorialClienteListadoViewModel
        {
            Clientes = clientes
        };

        return View(model);
    }



    // HISTORIAL COMPLETO DE UN CLIENTE
    public async Task<IActionResult> Details(int id)
    {
        var cliente = await _context.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente == null)
            return NotFound();

        // CONSULTAR TODAS LAS VENTAS DEL CLIENTE
        var ventasCliente = await _context.Ventas
            .AsNoTracking()
            .Include(v => v.Abonos)
            .Where(v => v.ClienteId == id)
            .OrderByDescending(v => v.FechaVenta)
            .ToListAsync();

        var ventas = ventasCliente
            .Select(v =>
            {
                decimal abonado = v.Abonos
                    .Where(a => a.TipoMovimiento == "Abono")
                    .Sum(a => a.Monto);

                decimal pagado = v.Abonos
                    .Where(a => a.TipoMovimiento == "Pago")
                    .Sum(a => a.Monto);

                // LAS VENTAS DE CONTADO SE CONSIDERAN PAGADAS
                if (v.CondicionVenta == "Contado")
                {
                    pagado = v.Total;
                    abonado = 0m;
                }

                decimal recibido = abonado + pagado;

                decimal saldo = v.CondicionVenta == "Contado"
                    ? 0m
                    : Math.Max(0m, v.Total - recibido);

                string estado = saldo <= 0
                    ? "Pagado"
                    : recibido > 0
                        ? "Parcial"
                        : "Pendiente";

                return new HistorialVentaClienteViewModel
                {
                    VentaId = v.Id,
                    NumeroVenta = v.NumeroVenta,
                    FechaVenta = v.FechaVenta,
                    CondicionVenta = v.CondicionVenta,
                    TotalVenta = v.Total,
                    TotalAbonado = abonado,
                    TotalPagado = pagado,
                    SaldoPendiente = saldo,
                    EstadoCuenta = estado
                };
            })
            .ToList();

        var model = new HistorialClienteViewModel
        {
            ClienteId = cliente.Id,
            CodigoCliente = cliente.CodigoCliente ?? string.Empty,
            NombreCliente = cliente.NombreCompleto,
            Cedula = cliente.Cedula,
            Telefono = cliente.Telefono,

            CantidadVentas = ventas.Count,

            TotalVentas = ventas.Sum(v => v.TotalVenta),

            TotalContado = ventas
                .Where(v => v.CondicionVenta == "Contado")
                .Sum(v => v.TotalVenta),

            TotalCredito = ventas
                .Where(v => v.CondicionVenta == "Credito")
                .Sum(v => v.TotalVenta),

            TotalConsignacion = ventas
                .Where(v => v.CondicionVenta == "Consignacion")
                .Sum(v => v.TotalVenta),

            TotalAbonado = ventas.Sum(v => v.TotalAbonado),

            TotalPagado = ventas.Sum(v => v.TotalPagado),

            SaldoPendiente = ventas.Sum(v => v.SaldoPendiente),

            Ventas = ventas
        };

        return View(model);
    }

}
