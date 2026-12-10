ALTER TABLE "Entregas"
    ADD COLUMN "Vehiculo" character varying(30),
    ADD COLUMN "OrdenRuta" integer,
    ADD COLUMN "LlegadaEstimada" time without time zone;

-- Lo que ya iba en la calle necesita vehículo y franja para que alguien pueda cerrarlo.
UPDATE "Entregas" SET
    "Vehiculo" = COALESCE("VehiculoExpress", 'Carro'),
    "Responsable" = 'Repartidor ' || COALESCE("VehiculoExpress", 'Carro'),
    "Franja" = COALESCE("Franja", CASE WHEN "HoraProgramada" < '11:30' THEN 'manana'
        WHEN "HoraProgramada" < '14:15' THEN 'mediodia' ELSE 'tarde' END)
WHERE "Estado" = 'EnCamino' OR ("VehiculoExpress" IS NOT NULL AND "RegresoBodega" IS NULL);
