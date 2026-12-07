using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionPedido : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> entidad)
    {
        entidad.ToTable("Orders");
        entidad.Property(registro => registro.ClaveConfirmacion).HasColumnName("ConfirmationKey");
        entidad.Property(registro => registro.ClienteId).HasColumnName("CustomerId");
        entidad.Property(registro => registro.FechaPedido).HasColumnName("OrderedOn");
        entidad.Property(registro => registro.Canal).HasColumnName("Channel").HasMaxLength(30);
        entidad.Property(registro => registro.Estado).HasColumnName("Status").HasConversion(estado => CodigosEstado.Guardar(estado), codigo => CodigosEstado.Leer(codigo)).HasMaxLength(20);
        entidad.HasIndex(pedido => pedido.ClaveConfirmacion).IsUnique();
        entidad.HasIndex(pedido => pedido.FechaPedido);
        entidad.Property(pedido => pedido.Total).HasPrecision(20, 2);
        entidad.HasOne(pedido => pedido.Cliente).WithMany().HasForeignKey(pedido => pedido.ClienteId).OnDelete(DeleteBehavior.Restrict);
        entidad.HasOne(pedido => pedido.Entrega).WithOne().HasForeignKey<Entrega>("OrderId").IsRequired();
        entidad.HasMany(pedido => pedido.Lineas).WithOne().HasForeignKey("OrderId").IsRequired();
    }
}
