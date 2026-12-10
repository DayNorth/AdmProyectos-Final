using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionMerma : IEntityTypeConfiguration<Merma>
{
    public void Configure(EntityTypeBuilder<Merma> entidad)
    {
        entidad.Property(registro => registro.LoteId);
        entidad.Property(registro => registro.Cantidad);
        entidad.Property(registro => registro.FechaRegistro);
        entidad.Property(registro => registro.Motivo).HasMaxLength(200);
        entidad.HasOne<Lote>().WithMany().HasForeignKey(merma => merma.LoteId).OnDelete(DeleteBehavior.Restrict);
        entidad.ToTable("Mermas", tabla => tabla.HasCheckConstraint("CK_Merma_Cantidad", "\"Cantidad\" > 0"));
    }
}
