ALTER TABLE "Products"
    ADD COLUMN "UnitCost" numeric(10,2),
    ADD COLUMN "SimulatedCost" boolean NOT NULL DEFAULT false,
    ADD CONSTRAINT "CK_Product_UnitCost" CHECK ("UnitCost" >= 0 AND (NOT "SimulatedCost" OR "UnitCost" IS NOT NULL));

ALTER TABLE "OrderLines"
    ADD COLUMN "UnitCost" numeric(10,2),
    ADD COLUMN "SimulatedCost" boolean NOT NULL DEFAULT false,
    ADD CONSTRAINT "CK_Line_UnitCost" CHECK ("UnitCost" >= 0 AND (NOT "SimulatedCost" OR "UnitCost" IS NOT NULL));
