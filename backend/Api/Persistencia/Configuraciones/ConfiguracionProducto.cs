using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionProducto : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> entidad)
    {
        entidad.Property(registro => registro.Nombre).HasMaxLength(100);
        entidad.Property(registro => registro.Categoria).HasMaxLength(50);
        entidad.Property(registro => registro.Descripcion).HasMaxLength(250);
        entidad.Property(registro => registro.Precio).HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoUnitario).HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoSimulado).HasDefaultValue(false);
        entidad.Property(registro => registro.StockMinimo);
        entidad.Property(registro => registro.DisponibleDesde);
        entidad.ToTable("Productos", tabla =>
        {
            tabla.HasCheckConstraint("CK_Producto_Importes", "\"StockMinimo\" >= 0 AND \"Precio\" >= 0");
            tabla.HasCheckConstraint("CK_Producto_Costo", "\"CostoUnitario\" >= 0 AND (NOT \"CostoSimulado\" OR \"CostoUnitario\" IS NOT NULL)");
        });
    }
}
