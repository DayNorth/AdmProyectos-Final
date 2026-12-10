using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionProductoProveedor : IEntityTypeConfiguration<ProductoProveedor>
{
    public void Configure(EntityTypeBuilder<ProductoProveedor> entidad)
    {
        entidad.ToTable("ProductosProveedores");
        entidad.Property(registro => registro.ProductoId);
        entidad.Property(registro => registro.ProveedorId);
        entidad.HasIndex(vinculo => new { vinculo.ProductoId, vinculo.ProveedorId }).IsUnique();
        entidad.HasOne<Producto>().WithMany().HasForeignKey(vinculo => vinculo.ProductoId);
        entidad.HasOne<Proveedor>().WithMany().HasForeignKey(vinculo => vinculo.ProveedorId);
    }
}
