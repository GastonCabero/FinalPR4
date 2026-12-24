using Microsoft.EntityFrameworkCore;
using Ventas.Models;

namespace Ventas.Data;

public class VentasDb(DbContextOptions<VentasDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<TipoCliente> TiposCliente => Set<TipoCliente>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Usuario>().HasIndex(u => u.Nombre).IsUnique();
        model.Entity<Pago>().HasKey(p => p.VentaId);
        model.Entity<Venta>().HasOne(v => v.Pago).WithOne()
            .HasForeignKey<Pago>(p => p.VentaId);
        model.Entity<TipoCliente>().HasIndex(t => t.Nombre).IsUnique();
        model.Entity<DescuentoVenta>().ToTable("DescuentosVenta").HasKey(d => d.VentaId);
        model.Entity<Venta>().HasOne(v => v.Descuento).WithOne()
            .HasForeignKey<DescuentoVenta>(d => d.VentaId);
        model.Entity<DetalleVenta>().HasOne<Producto>().WithMany()
            .HasForeignKey(d => d.ProductoId);

        foreach (var relacion in model.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            relacion.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
