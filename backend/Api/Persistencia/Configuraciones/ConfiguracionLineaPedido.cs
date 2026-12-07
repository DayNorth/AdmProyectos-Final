using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionLineaPedido : IEntityTypeConfiguration<LineaPedido>
{
    public void Configure(EntityTypeBuilder<LineaPedido> entidad)
    {
        entidad.Property(registro => registro.ProductoId).HasColumnName("ProductId");
        entidad.Property(registro => registro.Cantidad).HasColumnName("Quantity");
        entidad.Property(registro => registro.PrecioUnitario).HasColumnName("UnitPrice").HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoUnitario).HasColumnName("UnitCost").HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoSimulado).HasColumnName("SimulatedCost").HasDefaultValue(false);
        entidad.HasMany(linea => linea.Asignaciones).WithOne().HasForeignKey("OrderLineId").IsRequired();
        entidad.HasOne(linea => linea.Producto).WithMany().HasForeignKey(linea => linea.ProductoId).OnDelete(DeleteBehavior.Restrict);
        entidad.ToTable("OrderLines", tabla =>
        {
            tabla.HasCheckConstraint("CK_Line_Amounts", "\"Quantity\" > 0 AND \"UnitPrice\" >= 0");
            tabla.HasCheckConstraint("CK_Line_UnitCost", "\"UnitCost\" >= 0 AND (NOT \"SimulatedCost\" OR \"UnitCost\" IS NOT NULL)");
        });
    }
}
