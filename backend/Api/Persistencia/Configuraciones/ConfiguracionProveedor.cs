using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionProveedor : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> entidad)
    {
        entidad.ToTable("Supplier");
        entidad.Property(registro => registro.Nombre).HasColumnName("Name").HasMaxLength(100);
        entidad.Property(registro => registro.Telefono).HasColumnName("Phone").HasMaxLength(20);
        entidad.Property(registro => registro.Correo).HasColumnName("Email").HasMaxLength(100);
        entidad.Property(registro => registro.Ubicacion).HasColumnName("Location").HasMaxLength(200);
    }
}
