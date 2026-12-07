using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionMerma : IEntityTypeConfiguration<Merma>
{
    public void Configure(EntityTypeBuilder<Merma> entidad)
    {
        entidad.Property(registro => registro.LoteId).HasColumnName("LotId");
        entidad.Property(registro => registro.Cantidad).HasColumnName("Quantity");
        entidad.Property(registro => registro.FechaRegistro).HasColumnName("RecordedOn");
        entidad.Property(registro => registro.Motivo).HasColumnName("Reason").HasMaxLength(200);
        entidad.HasOne<Lote>().WithMany().HasForeignKey(merma => merma.LoteId).OnDelete(DeleteBehavior.Restrict);
        entidad.ToTable("Discards", tabla => tabla.HasCheckConstraint("CK_Discard_Quantity", "\"Quantity\" > 0"));
    }
}
