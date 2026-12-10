using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionCliente : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> entidad)
    {
        entidad.ToTable("Clientes");
        entidad.Property(registro => registro.Nombre).HasMaxLength(100);
        entidad.Property(registro => registro.Correo).HasMaxLength(100);
        entidad.Property(registro => registro.Telefono).HasMaxLength(20);
        entidad.Property(registro => registro.Direccion).HasMaxLength(200);
    }
}
