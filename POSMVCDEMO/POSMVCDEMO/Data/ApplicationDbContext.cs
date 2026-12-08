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
    }

}