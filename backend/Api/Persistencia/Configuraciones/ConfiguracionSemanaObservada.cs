using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionSemanaObservada : IEntityTypeConfiguration<SemanaObservada>
{
    public void Configure(EntityTypeBuilder<SemanaObservada> entidad)
    {
        entidad.ToTable("Cobertura");
        entidad.Property(registro => registro.Semana);
        entidad.Property(registro => registro.Origen);
        entidad.Property(registro => registro.Evento);
        entidad.HasKey(semana => semana.Semana);
    }
}
