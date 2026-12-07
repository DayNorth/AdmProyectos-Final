using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionProducto : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> entidad)
    {
        entidad.Property(registro => registro.Nombre).HasColumnName("Name").HasMaxLength(100);
        entidad.Property(registro => registro.Categoria).HasColumnName("Category").HasMaxLength(50);
        entidad.Property(registro => registro.Descripcion).HasColumnName("Description").HasMaxLength(250);
        entidad.Property(registro => registro.Precio).HasColumnName("Price").HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoUnitario).HasColumnName("UnitCost").HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoSimulado).HasColumnName("SimulatedCost").HasDefaultValue(false);
        entidad.Property(registro => registro.StockMinimo).HasColumnName("MinimumStock");
        entidad.Property(registro => registro.DisponibleDesde).HasColumnName("AvailableFrom");
        entidad.ToTable("Products", tabla =>
        {
            tabla.HasCheckConstraint("CK_Product_Amounts", "\"MinimumStock\" >= 0 AND \"Price\" >= 0");
            tabla.HasCheckConstraint("CK_Product_UnitCost", "\"UnitCost\" >= 0 AND (NOT \"SimulatedCost\" OR \"UnitCost\" IS NOT NULL)");
        });
    }
}
