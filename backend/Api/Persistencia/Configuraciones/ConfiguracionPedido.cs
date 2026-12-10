using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionPedido : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> entidad)
    {
        entidad.ToTable("Pedidos");
        entidad.Property(registro => registro.ClaveConfirmacion);
        entidad.Property(registro => registro.ClienteId);
        entidad.Property(registro => registro.FechaPedido);
        entidad.Property(registro => registro.Canal).HasMaxLength(30);
        entidad.Property(registro => registro.Estado).HasConversion<string>().HasMaxLength(20);
        entidad.HasIndex(pedido => pedido.ClaveConfirmacion).IsUnique();
        entidad.HasIndex(pedido => pedido.FechaPedido);
        entidad.Property(pedido => pedido.Total).HasPrecision(20, 2);
        entidad.HasOne(pedido => pedido.Cliente).WithMany().HasForeignKey(pedido => pedido.ClienteId).OnDelete(DeleteBehavior.Restrict);
        entidad.HasOne(pedido => pedido.Entrega).WithOne().HasForeignKey<Entrega>("PedidoId").IsRequired();
        entidad.HasMany(pedido => pedido.Lineas).WithOne().HasForeignKey("PedidoId").IsRequired();
    }
}
