using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionCliente : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> entidad)
    {
        entidad.ToTable("Customers");
        entidad.Property(registro => registro.Nombre).HasColumnName("Name").HasMaxLength(100);
        entidad.Property(registro => registro.Correo).HasColumnName("Email").HasMaxLength(100);
        entidad.Property(registro => registro.Telefono).HasColumnName("Phone").HasMaxLength(20);
        entidad.Property(registro => registro.Direccion).HasColumnName("Address").HasMaxLength(200);
    }
}
