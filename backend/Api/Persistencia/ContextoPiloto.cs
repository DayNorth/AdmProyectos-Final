using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal sealed class ContextoPiloto(DbContextOptions<ContextoPiloto> opciones) : DbContext(opciones)
{
    internal DbSet<Pedido> Pedidos => Set<Pedido>();
    internal DbSet<Lote> Lotes => Set<Lote>();
    internal DbSet<Producto> Productos => Set<Producto>();
    internal DbSet<Cliente> Clientes => Set<Cliente>();
    internal DbSet<SemanaObservada> Cobertura => Set<SemanaObservada>();
    internal DbSet<Pronostico> Pronosticos => Set<Pronostico>();

    protected override void OnModelCreating(ModelBuilder modelo) =>
        modelo.ApplyConfigurationsFromAssembly(typeof(ContextoPiloto).Assembly);
}
