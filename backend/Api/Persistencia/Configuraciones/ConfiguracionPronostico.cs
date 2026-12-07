using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionPronostico : IEntityTypeConfiguration<Pronostico>
{
    public void Configure(EntityTypeBuilder<Pronostico> entidad)
    {
        entidad.ToTable("Forecasts");
        entidad.Ignore(pronostico => pronostico.Metodo);
        entidad.Property(registro => registro.ProductoId).HasColumnName("ProductId");
        entidad.Property(registro => registro.Semana).HasColumnName("Week");
        entidad.Property(registro => registro.Corte).HasColumnName("Cutoff");
        entidad.Property(registro => registro.Cantidad).HasColumnName("Quantity").HasPrecision(20, 4);
        entidad.HasKey(pronostico => new { pronostico.ProductoId, pronostico.Semana });
        entidad.HasOne<Producto>().WithMany().HasForeignKey(pronostico => pronostico.ProductoId);
    }
}
