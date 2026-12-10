using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionProveedor : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> entidad)
    {
        entidad.ToTable("Proveedores");
        entidad.Property(registro => registro.Nombre).HasMaxLength(100);
        entidad.Property(registro => registro.Telefono).HasMaxLength(20);
        entidad.Property(registro => registro.Correo).HasMaxLength(100);
        entidad.Property(registro => registro.Ubicacion).HasMaxLength(200);
    }
}
