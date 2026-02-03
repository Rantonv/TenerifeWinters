using Microsoft.EntityFrameworkCore;
using TiendaRopaApi.Models;

namespace TiendaRopaApi.Data;

public class TiendaDbContext : DbContext
{
    public TiendaDbContext(DbContextOptions<TiendaDbContext> options) : base(options)
    {
    }

    public DbSet<Producto> Productos { get; set; } = null!;
    public DbSet<Pedido> Pedidos { get; set; } = null!;
    public DbSet<DetallePedido> DetallesPedido { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuración Productos
        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasIndex(e => e.Nombre);
            entity.HasIndex(e => e.Categoria);
        });

        // Configuración Pedidos
        modelBuilder.Entity<Pedido>(entity =>
        {
            entity.HasIndex(e => e.Estado);
            entity.HasIndex(e => e.ClienteEmail);

            entity.HasMany(p => p.Detalles)
                .WithOne(d => d.Pedido)
                .HasForeignKey(d => d.PedidoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuración DetallesPedido
        modelBuilder.Entity<DetallePedido>(entity =>
        {
            entity.HasIndex(e => e.PedidoId);

            entity.HasOne(d => d.Producto)
                .WithMany()
                .HasForeignKey(d => d.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
