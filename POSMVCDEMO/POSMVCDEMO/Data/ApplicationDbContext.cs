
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
<<<<<<< Updated upstream
=======

    public DbSet<Productos> Productos { get; set; }

    public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
>>>>>>> Stashed changes

    // TABLAS DEL MODULO DE VENTAS
    public DbSet<Ventas> Ventas { get; set; }

    public DbSet<DetalleVentas> DetallesVenta { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

<<<<<<< Updated upstream
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("Clientes");
=======
        // CONFIGURACION DE CLIENTES
        modelBuilder.Entity<Cliente>()
            .ToTable("Clientes");
>>>>>>> Stashed changes

            entity.HasKey(c => c.Id);

<<<<<<< Updated upstream
            entity.HasIndex(c => c.Cedula)
                .IsUnique();
        });
    }
}
=======
        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.Cedula)
            .IsUnique();

        // CONFIGURACION DE PRODUCTOS
        modelBuilder.Entity<Productos>()
            .HasIndex(p => p.CodigoBarras)
            .IsUnique();

        // CONFIGURACION DE VENTAS
        modelBuilder.Entity<Ventas>()
            .HasIndex(v => v.NumeroVenta)
            .IsUnique();

        modelBuilder.Entity<Ventas>()
            .HasMany(v => v.Detalles)
            .WithOne(d => d.Venta)
            .HasForeignKey(d => d.VentaId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Ventas>()
            .HasOne(v => v.Cliente)
            .WithMany()
            .HasForeignKey(v => v.ClienteId)
            .OnDelete(DeleteBehavior.SetNull);

        // CONFIGURACION DE DETALLES DE VENTA
        modelBuilder.Entity<DetalleVentas>()
            .HasOne(d => d.Producto)
            .WithMany()
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetalleVentas>()
            .HasIndex(d => d.VentaId);

        modelBuilder.Entity<DetalleVentas>()
            .HasIndex(d => d.ProductoId);
    }
}
>>>>>>> Stashed changes
