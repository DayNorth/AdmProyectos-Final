using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionEntrega : IEntityTypeConfiguration<Entrega>
{
    public void Configure(EntityTypeBuilder<Entrega> entidad)
    {
        entidad.ToTable("Delivery", tabla => tabla.HasCheckConstraint("CK_Delivery_Planning", """
            ("Latitude" IS NULL AND "Longitude" IS NULL AND "WindowStart" IS NULL AND "WindowEnd" IS NULL)
            OR ("Latitude" IS NOT NULL AND "Longitude" IS NOT NULL AND "WindowStart" IS NOT NULL AND "WindowEnd" IS NOT NULL
                AND "Latitude" BETWEEN -90 AND 90 AND "Longitude" BETWEEN -180 AND 180 AND "WindowStart" < "WindowEnd")
            """));
        entidad.Property(registro => registro.Direccion).HasColumnName("Address").HasMaxLength(200);
        entidad.Property(registro => registro.FechaProgramada).HasColumnName("ScheduledOn");
        entidad.Property(registro => registro.HoraProgramada).HasColumnName("ScheduledAt");
        entidad.Property(registro => registro.Responsable).HasColumnName("Assignee").HasMaxLength(100);
        entidad.Property(registro => registro.Estado).HasColumnName("Status").HasConversion(estado => CodigosEstado.Guardar(estado), codigo => CodigosEstado.Leer(codigo)).HasMaxLength(20);
        entidad.Property(registro => registro.FechaEntrega).HasColumnName("DeliveredAt");
        entidad.Property(registro => registro.Latitud).HasColumnName("Latitude");
        entidad.Property(registro => registro.Longitud).HasColumnName("Longitude");
        entidad.Property(registro => registro.VentanaInicio).HasColumnName("WindowStart");
        entidad.Property(registro => registro.VentanaFin).HasColumnName("WindowEnd");
        entidad.Property(registro => registro.Franja).HasColumnName("DeliverySlot").HasMaxLength(15);
        entidad.Property(registro => registro.VehiculoExpress).HasColumnName("ExpressVehicle").HasMaxLength(30);
        entidad.Property(registro => registro.RegresoBodega).HasColumnName("ReturnedAt");
        entidad.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Delivery_Slot", "\"DeliverySlot\" IN ('manana', 'mediodia', 'tarde', 'express')");
            tabla.HasCheckConstraint("CK_Delivery_ExpressVehicle", """
                ("ExpressVehicle" IS NULL OR ("DeliverySlot" IS NOT DISTINCT FROM 'express' AND "ExpressVehicle" IN ('Carro', 'Motocicleta')))
                AND ("ReturnedAt" IS NULL OR "ExpressVehicle" IS NOT NULL)
                """);
        });
    }
}
