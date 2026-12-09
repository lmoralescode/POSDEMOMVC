
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Data;
using PuntoVenta.Models.ViewModels;

namespace PuntoVenta.Controllers;

public class VencimientosController : Controller
{
    private readonly ApplicationDbContext _context;

    public VencimientosController(ApplicationDbContext context)
    {
        _context = context;
    }

    // LISTADO DE VENCIMIENTOS
    public async Task<IActionResult> Index(
        string? buscar,
        string? condicion,
        string? estado,
        DateTime? desde,
        DateTime? hasta)
    {
        condicion = string.IsNullOrWhiteSpace(condicion)
            ? "Todas"
            : condicion;

        estado = string.IsNullOrWhiteSpace(estado)
            ? "Todos"
            : estado;

        var hoy = DateTime.Today;
        var limiteProximo = hoy.AddDays(7);

        var consulta = _context.Ventas
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Abonos)
            .Where(v =>
                (v.CondicionVenta == "Credito" ||
                 v.CondicionVenta == "Consignacion") &&
                v.FechaVencimiento != null)
            .AsQueryable();

        // BUSCAR POR CONDUCE O CLIENTE
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            consulta = consulta.Where(v =>
                v.NumeroVenta.Contains(buscar) ||
                (v.Cliente != null &&
                 (v.Cliente.Nombre.Contains(buscar) ||
                  v.Cliente.Apellidos.Contains(buscar))));
        }

        // FILTRAR POR CONDICIÓN
        if (condicion == "Credito" ||
            condicion == "Consignacion")
        {
            consulta = consulta.Where(v =>
                v.CondicionVenta == condicion);
        }

        // FILTRAR DESDE LA FECHA DE VENTA
        if (desde.HasValue)
        {
            consulta = consulta.Where(v =>
                v.FechaVenta >= desde.Value.Date);
        }

        // FILTRAR HASTA LA FECHA DE VENTA
        if (hasta.HasValue)
        {
            var fechaLimite = hasta.Value.Date.AddDays(1);

            consulta = consulta.Where(v =>
                v.FechaVenta < fechaLimite);
        }

        var ventas = await consulta
            .OrderBy(v => v.FechaVencimiento)
            .ToListAsync();

        var vencimientos = ventas.Select(v =>
        {
            decimal abonado = v.Abonos.Sum(a => a.Monto);
            decimal saldo = Math.Max(0m, v.Total - abonado);

            string estadoCuenta;
            int? diasRestantes = null;

            if (saldo <= 0)
            {
                estadoCuenta = "Pagada";
            }
            else
            {
                diasRestantes =
                    (v.FechaVencimiento!.Value.Date - hoy).Days;

                if (diasRestantes < 0)
                {
                    estadoCuenta = "Vencida";
                }
                else if (diasRestantes <= 7)
                {
                    estadoCuenta = "Próxima a vencer";
                }
                else
                {
                    estadoCuenta = "Pendiente";
                }
            }

            return new VencimientoItemViewModel
            {
                VentaId = v.Id,
                NumeroVenta = v.NumeroVenta,
                NombreCliente = v.Cliente?.NombreCompleto ?? "Cliente",
                FechaVenta = v.FechaVenta,
                FechaVencimiento = v.FechaVencimiento,
                CondicionVenta = v.CondicionVenta,
                TotalVenta = v.Total,
                TotalAbonado = abonado,
                SaldoPendiente = saldo,
                Estado = estadoCuenta,
                DiasRestantes = diasRestantes
            };
        }).ToList();

        // FILTRAR POR ESTADO
        if (estado != "Todos")
        {
            vencimientos = vencimientos
                .Where(v => v.Estado == estado)
                .ToList();
        }

        var model = new VencimientoViewModel
        {
            Buscar = buscar,
            Condicion = condicion,
            Estado = estado,
            Desde = desde,
            Hasta = hasta,

            Vencimientos = vencimientos,

            TotalPendiente = vencimientos
                .Where(v => v.SaldoPendiente > 0)
                .Sum(v => v.SaldoPendiente),

            TotalVencido = vencimientos
                .Where(v => v.Estado == "Vencida")
                .Sum(v => v.SaldoPendiente),

            TotalProximoVencer = vencimientos
                .Where(v => v.Estado == "Próxima a vencer")
                .Sum(v => v.SaldoPendiente),

            CantidadVencidas = vencimientos
                .Count(v => v.Estado == "Vencida"),

            CantidadProximas = vencimientos
                .Count(v => v.Estado == "Próxima a vencer"),

            CantidadPagadas = vencimientos
                .Count(v => v.Estado == "Pagada")
        };

        return View(model);
    }
}
