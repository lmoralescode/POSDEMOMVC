
using Microsoft.EntityFrameworkCore;
using PuntoVenta.Models;

namespace PuntoVenta.Data;

public class ApplicationDbContext : DbContext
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
    }
}
