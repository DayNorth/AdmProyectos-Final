using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionSemanaObservada : IEntityTypeConfiguration<SemanaObservada>
{
    public void Configure(EntityTypeBuilder<SemanaObservada> entidad)
    {
        entidad.ToTable("Coverage");
        entidad.Property(registro => registro.Semana).HasColumnName("Week");
        entidad.Property(registro => registro.Origen).HasColumnName("Source");
        entidad.Property(registro => registro.Evento).HasColumnName("Event");
        entidad.HasKey(semana => semana.Semana);
    }
}
