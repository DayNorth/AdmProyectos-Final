using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionAsignacionLote : IEntityTypeConfiguration<AsignacionLote>
{
    public void Configure(EntityTypeBuilder<AsignacionLote> entidad)
    {
        entidad.Property(registro => registro.LoteId).HasColumnName("LotId");
        entidad.Property(registro => registro.Cantidad).HasColumnName("Quantity");
        entidad.HasOne<Lote>().WithMany().HasForeignKey(asignacion => asignacion.LoteId).OnDelete(DeleteBehavior.Restrict);
        entidad.ToTable("LotAllocations", tabla => tabla.HasCheckConstraint("CK_Allocation_Quantity", "\"Quantity\" > 0"));
    }
}
