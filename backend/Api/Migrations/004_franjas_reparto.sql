ALTER TABLE "Delivery"
    ADD COLUMN "DeliverySlot" character varying(15),
    ADD COLUMN "ExpressVehicle" character varying(30),
    ADD COLUMN "ReturnedAt" timestamp with time zone,
    ADD CONSTRAINT "CK_Delivery_Slot" CHECK ("DeliverySlot" IN ('manana', 'mediodia', 'tarde', 'express')),
    ADD CONSTRAINT "CK_Delivery_ExpressVehicle" CHECK (
        ("ExpressVehicle" IS NULL OR ("DeliverySlot" IS NOT DISTINCT FROM 'express' AND "ExpressVehicle" IN ('Carro', 'Motocicleta')))
        AND ("ReturnedAt" IS NULL OR "ExpressVehicle" IS NOT NULL));
