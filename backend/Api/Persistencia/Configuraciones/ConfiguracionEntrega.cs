using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia.Configuraciones;

internal sealed class ConfiguracionEntrega : IEntityTypeConfiguration<Entrega>
{
    public void Configure(EntityTypeBuilder<Entrega> entidad)
    {
        entidad.ToTable("Entregas", tabla => tabla.HasCheckConstraint("CK_Entrega_Planificacion", """
            ("Latitud" IS NULL AND "Longitud" IS NULL AND "VentanaInicio" IS NULL AND "VentanaFin" IS NULL)
            OR ("Latitud" IS NOT NULL AND "Longitud" IS NOT NULL AND "VentanaInicio" IS NOT NULL AND "VentanaFin" IS NOT NULL
                AND "Latitud" BETWEEN -90 AND 90 AND "Longitud" BETWEEN -180 AND 180 AND "VentanaInicio" < "VentanaFin")
            """));
        entidad.Property(registro => registro.Direccion).HasMaxLength(200);
        entidad.Property(registro => registro.FechaProgramada);
        entidad.Property(registro => registro.HoraProgramada);
        entidad.Property(registro => registro.Responsable).HasMaxLength(100);
        entidad.Property(registro => registro.Estado).HasConversion<string>().HasMaxLength(20);
        entidad.Property(registro => registro.FechaEntrega);
        entidad.Property(registro => registro.Latitud);
        entidad.Property(registro => registro.Longitud);
        entidad.Property(registro => registro.VentanaInicio);
        entidad.Property(registro => registro.VentanaFin);
        entidad.Property(registro => registro.Franja).HasMaxLength(15);
        entidad.Property(registro => registro.VehiculoExpress).HasMaxLength(30);
        entidad.Property(registro => registro.Vehiculo).HasMaxLength(30);
        entidad.Property(registro => registro.RegresoBodega);
        entidad.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Entrega_Franja", "\"Franja\" IN ('manana', 'mediodia', 'tarde', 'express')");
            tabla.HasCheckConstraint("CK_Entrega_VehiculoExpress", """
                ("VehiculoExpress" IS NULL OR ("Franja" IS NOT DISTINCT FROM 'express' AND "VehiculoExpress" IN ('Carro', 'Motocicleta')))
                AND ("RegresoBodega" IS NULL OR "VehiculoExpress" IS NOT NULL)
                """);
        });
    }
}
