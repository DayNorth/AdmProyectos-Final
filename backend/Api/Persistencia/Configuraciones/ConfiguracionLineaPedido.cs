using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionLineaPedido : IEntityTypeConfiguration<LineaPedido>
{
    public void Configure(EntityTypeBuilder<LineaPedido> entidad)
    {
        entidad.Property(registro => registro.ProductoId);
        entidad.Property(registro => registro.Cantidad);
        entidad.Property(registro => registro.PrecioUnitario).HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoUnitario).HasPrecision(10, 2);
        entidad.Property(registro => registro.CostoSimulado).HasDefaultValue(false);
        entidad.HasMany(linea => linea.Asignaciones).WithOne().HasForeignKey("LineaPedidoId").IsRequired();
        entidad.HasOne(linea => linea.Producto).WithMany().HasForeignKey(linea => linea.ProductoId).OnDelete(DeleteBehavior.Restrict);
        entidad.ToTable("LineasPedido", tabla =>
        {
            tabla.HasCheckConstraint("CK_LineaPedido_Importes", "\"Cantidad\" > 0 AND \"PrecioUnitario\" >= 0");
            tabla.HasCheckConstraint("CK_LineaPedido_Costo", "\"CostoUnitario\" >= 0 AND (NOT \"CostoSimulado\" OR \"CostoUnitario\" IS NOT NULL)");
        });
    }
}
