# Entity identity audit and indexing

These requirements apply across the [Inventory API stories](README.md).

## Entity identity

Every persisted domain entity implements `IAuditedEntity` and has an `Id` mapped to a SQL Server `int NOT NULL IDENTITY(1,1)` primary key. EF Core treats the ID as database-generated. Foreign keys reference these integer primary keys.

Use a first-class `ProductCategory` entity for category assignments so each assignment has an ID and audit fields. `ProductTranslation` and `ProductCategory` retain their business uniqueness rules through unique indexes.

## Audit policy

`IAuditedEntity` exposes `CreatedOn` and `ModifiedOn`. Both are stored in UTC. Set both to the same timestamp when inserting an entity, preserve `CreatedOn` on updates, and advance `ModifiedOn` when the entity changes. Audit values are set centrally during EF Core saves and are server-managed.

The creation migration assigns a fixed UTC Unix epoch timestamp to the seeded categories. The audit columns have no SQL defaults, so inserts performed directly in SQL must supply both values.

A product's edit version remains separate from its audit timestamps. Gallery mutations do not change the product ETag. The audit fields record creation and latest modification of each surviving row.

## Indexes

| Entity | Index | Purpose |
|---|---|---|
| `Product` | Unique `Sku` | Prevents duplicate normalized SKUs. |
| `Category` | Unique `Name` with case-insensitive comparison | Prevents duplicate category names after trimming. |
| `ProductTranslation` | Unique `(ProductId, LanguageCode)` | Enforces one translation per product and language and supports language lookup for a product. |
| `ProductCategory` | Unique `(ProductId, CategoryId)` and index on `(CategoryId, ProductId)` | Prevents duplicate assignments and supports lookup from products and category filtering. |
| `ProductImage` | Index on `(ProductId, Id)` | Supports gallery lookup in ascending image ID order and selection of the cover. |

The product version is a SQL Server `rowversion` column. The image table uses its `(ProductId, Id)` index for gallery reads and cover selection.

## Acceptance criteria

- **AC1** — Every persisted entity has a generated, nonnullable integer primary key and both audit columns.
- **AC2** — Application inserts set both UTC timestamps. Updates preserve `CreatedOn` and advance `ModifiedOn` on changed rows.
- **AC3** — Create and update request contracts exclude IDs and audit timestamps.
- **AC4** — SQL Server enforces uniqueness of SKU, case-insensitive category name, product-language pairs, and product-category pairs.
- **AC5** — Image mutations preserve the product edit token.
