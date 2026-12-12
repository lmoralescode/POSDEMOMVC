
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Models;

namespace PuntoVenta.Data;

public class ApplicationDbContext : IdentityDbContext<Usuario>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Cliente> Clientes { get; set; }

    public DbSet<Productos> Productos { get; set; }

    public DbSet<MovimientoInventario> MovimientosInventario { get; set; }

    public DbSet<Ventas> Ventas { get; set; }

    public DbSet<DetalleVentas> DetallesVenta { get; set; }

    public DbSet<AbonoVenta> AbonosVenta { get; set; }

    // PROVEEDORES Y COMPRAS
    public DbSet<Proveedor> Proveedores { get; set; }

    public DbSet<Compra> Compras { get; set; }

    public DbSet<DetalleCompra> DetallesCompra { get; set; }

    public DbSet<CuentaPorPagar> CuentasPorPagar { get; set; }

    public DbSet<AbonoCuentaPorPagar> AbonosCuentasPorPagar { get; set; }

    public DbSet<Vendedor> Vendedores { get; set; }

    public DbSet<ComisionVendedor> ComisionesVendedores { get; set; }

    public DbSet<PagoComision> PagosComisiones { get; set; }

    public DbSet<DetallePagoComision> DetallesPagosComisiones { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // CONFIGURACIÓN DE CLIENTES
        modelBuilder.Entity<Cliente>()
            .ToTable("Clientes");

        modelBuilder.Entity<Cliente>()
            .HasKey(c => c.Id);

        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.Cedula)
            .IsUnique();

        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.CodigoCliente)
            .IsUnique();

        // CONFIGURACIÓN DE PRODUCTOS
        modelBuilder.Entity<Productos>()
            .HasIndex(p => p.CodigoBarras)
            .IsUnique();

        // CONFIGURACIÓN DE VENTAS
        modelBuilder.Entity<Ventas>()
            .ToTable("Ventas");

        modelBuilder.Entity<Ventas>()
            .HasKey(v => v.Id);

        modelBuilder.Entity<Ventas>()
            .HasIndex(v => v.NumeroVenta)
            .IsUnique();

        modelBuilder.Entity<Ventas>()
            .HasOne(v => v.Cliente)
            .WithMany()
            .HasForeignKey(v => v.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE VENDEDORES EN VENTAS
        modelBuilder.Entity<Ventas>()
            .HasOne(v => v.Vendedor)
            .WithMany(v => v.Ventas)
            .HasForeignKey(v => v.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE DETALLES DE VENTA
        modelBuilder.Entity<DetalleVentas>()
            .ToTable("DetallesVenta");

        modelBuilder.Entity<DetalleVentas>()
            .HasKey(d => d.Id);

        modelBuilder.Entity<DetalleVentas>()
            .HasOne(d => d.Venta)
            .WithMany(v => v.Detalles)
            .HasForeignKey(d => d.VentaId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DetalleVentas>()
            .HasOne(d => d.Producto)
            .WithMany()
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE ABONOS
        modelBuilder.Entity<AbonoVenta>()
            .ToTable("AbonosVenta");

        modelBuilder.Entity<AbonoVenta>()
            .HasKey(a => a.Id);

        modelBuilder.Entity<AbonoVenta>()
            .HasIndex(a => a.NumeroRecibo)
            .IsUnique();

        modelBuilder.Entity<AbonoVenta>()
            .HasIndex(a => a.VentaId);

        modelBuilder.Entity<AbonoVenta>()
            .HasOne(a => a.Venta)
            .WithMany(v => v.Abonos)
            .HasForeignKey(a => a.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE PROVEEDORES
        modelBuilder.Entity<Proveedor>()
            .ToTable("Proveedores");

        modelBuilder.Entity<Proveedor>()
            .HasKey(p => p.Id);

        modelBuilder.Entity<Proveedor>()
            .HasIndex(p => p.CodigoProveedor)
            .IsUnique();

        // CONFIGURACIÓN DE COMPRAS
        modelBuilder.Entity<Compra>()
            .ToTable("Compras");

        modelBuilder.Entity<Compra>()
            .HasKey(c => c.Id);

        modelBuilder.Entity<Compra>()
            .HasIndex(c => c.NumeroCompra)
            .IsUnique();

        modelBuilder.Entity<Compra>()
            .HasOne(c => c.Proveedor)
            .WithMany()
            .HasForeignKey(c => c.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE DETALLES DE COMPRA
        modelBuilder.Entity<DetalleCompra>()
            .ToTable("DetallesCompra");

        // RELACIÓN ENTRE COMPRAS Y MOVIMIENTOS DE INVENTARIO
        modelBuilder.Entity<MovimientoInventario>()
            .HasOne(m => m.Compra)
            .WithMany(c => c.MovimientosInventario)
            .HasForeignKey(m => m.CompraId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetalleCompra>()
            .HasKey(d => d.Id);

        modelBuilder.Entity<DetalleCompra>()
            .HasOne(d => d.Compra)
            .WithMany(c => c.Detalles)
            .HasForeignKey(d => d.CompraId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DetalleCompra>()
            .HasOne(d => d.Producto)
            .WithMany()
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        // COMPRA - CUENTA POR PAGAR (UNO A UNO)
        modelBuilder.Entity<Compra>()
            .HasOne(c => c.CuentaPorPagar)
            .WithOne(cp => cp.Compra)
            .HasForeignKey<CuentaPorPagar>(cp => cp.CompraId)
            .OnDelete(DeleteBehavior.Restrict);

        // CUENTA POR PAGAR - PROVEEDOR
        modelBuilder.Entity<CuentaPorPagar>()
            .HasOne(cp => cp.Proveedor)
            .WithMany()
            .HasForeignKey(cp => cp.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);

        // CUENTA POR PAGAR - ABONOS
        modelBuilder.Entity<AbonoCuentaPorPagar>()
            .HasOne(a => a.CuentaPorPagar)
            .WithMany(cp => cp.Abonos)
            .HasForeignKey(a => a.CuentaPorPagarId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE COMISIONES DE VENDEDORES
        modelBuilder.Entity<ComisionVendedor>()
            .HasOne(c => c.Vendedor)
            .WithMany()
            .HasForeignKey(c => c.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ComisionVendedor>()
            .HasOne(c => c.Venta)
            .WithMany()
            .HasForeignKey(c => c.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ComisionVendedor>()
            .HasOne(c => c.AbonoVenta)
            .WithMany()
            .HasForeignKey(c => c.AbonoVentaId)
            .OnDelete(DeleteBehavior.Restrict);

        // CONFIGURACIÓN DE PAGOS DE COMISIONES
        modelBuilder.Entity<PagoComision>()
            .HasOne(p => p.Vendedor)
            .WithMany()
            .HasForeignKey(p => p.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PagoComision>()
            .HasIndex(p => p.NumeroRecibo)
            .IsUnique();

        // EVITAR COMISIONES DUPLICADAS POR ABONO
        modelBuilder.Entity<ComisionVendedor>()
            .HasIndex(c => c.AbonoVentaId)
            .IsUnique()
            .HasFilter("\"AbonoVentaId\" IS NOT NULL");

        // RELACIÓN ENTRE PAGOS Y DETALLES DE PAGOS DE COMISIONES
        modelBuilder.Entity<DetallePagoComision>()
            .HasOne(d => d.PagoComision)
            .WithMany(p => p.Detalles)
            .HasForeignKey(d => d.PagoComisionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetallePagoComision>()
            .HasOne(d => d.ComisionVendedor)
            .WithMany()
            .HasForeignKey(d => d.ComisionVendedorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
