ALTER TABLE "Delivery"
    ADD COLUMN "Latitude" double precision,
    ADD COLUMN "Longitude" double precision,
    ADD COLUMN "WindowStart" time without time zone,
    ADD COLUMN "WindowEnd" time without time zone,
    ADD CONSTRAINT "CK_Delivery_Planning" CHECK (
        ("Latitude" IS NULL AND "Longitude" IS NULL AND "WindowStart" IS NULL AND "WindowEnd" IS NULL)
        OR ("Latitude" IS NOT NULL AND "Longitude" IS NOT NULL AND "WindowStart" IS NOT NULL AND "WindowEnd" IS NOT NULL
            AND "Latitude" BETWEEN -90 AND 90 AND "Longitude" BETWEEN -180 AND 180 AND "WindowStart" < "WindowEnd")
    );
