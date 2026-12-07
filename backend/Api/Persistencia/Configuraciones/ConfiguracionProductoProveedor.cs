using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionProductoProveedor : IEntityTypeConfiguration<ProductoProveedor>
{
    public void Configure(EntityTypeBuilder<ProductoProveedor> entidad)
    {
        entidad.ToTable("ProductSupplier");
        entidad.Property(registro => registro.ProductoId).HasColumnName("ProductId");
        entidad.Property(registro => registro.ProveedorId).HasColumnName("SupplierId");
        entidad.HasIndex(vinculo => new { vinculo.ProductoId, vinculo.ProveedorId }).IsUnique();
        entidad.HasOne<Producto>().WithMany().HasForeignKey(vinculo => vinculo.ProductoId);
        entidad.HasOne<Proveedor>().WithMany().HasForeignKey(vinculo => vinculo.ProveedorId);
    }
}
