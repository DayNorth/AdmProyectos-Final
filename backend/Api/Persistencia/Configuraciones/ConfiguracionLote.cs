using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionLote : IEntityTypeConfiguration<Lote>
{
    public void Configure(EntityTypeBuilder<Lote> entidad)
    {
        entidad.Property(registro => registro.ProductoId).HasColumnName("ProductId");
        entidad.Property(registro => registro.FechaIngreso).HasColumnName("ReceivedOn");
        entidad.Property(registro => registro.Cantidad).HasColumnName("Quantity");
        entidad.HasOne<Producto>().WithMany().HasForeignKey(lote => lote.ProductoId).OnDelete(DeleteBehavior.Restrict);
        entidad.HasIndex(lote => new { lote.ProductoId, lote.FechaIngreso, lote.Id });
        entidad.ToTable("Lots", tabla => tabla.HasCheckConstraint("CK_Lot_Quantity", "\"Quantity\" >= 0"));
    }
}
