using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionAsignacionLote : IEntityTypeConfiguration<AsignacionLote>
{
    public void Configure(EntityTypeBuilder<AsignacionLote> entidad)
    {
        entidad.Property(registro => registro.LoteId);
        entidad.Property(registro => registro.Cantidad);
        entidad.HasOne<Lote>().WithMany().HasForeignKey(asignacion => asignacion.LoteId).OnDelete(DeleteBehavior.Restrict);
        entidad.ToTable("AsignacionesLote", tabla => tabla.HasCheckConstraint("CK_AsignacionLote_Cantidad", "\"Cantidad\" > 0"));
    }
}
