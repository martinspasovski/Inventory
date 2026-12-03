# API-01 Create a product

## User story and dependencies

As an inventory editor, I want to create a product with a SKU, stock, translations, and optional categories so I can add it to inventory.

**Endpoint** `POST /products`

**Parent feature** [Inventory API](README.md). **Prerequisites** Product, translation, and category assignment persistence. The initial migration seeds categories that can be assigned immediately. **Related** [API-05](API-05-manage-categories.md) manages the catalog, [API-02](API-02-read-product.md) returns product details, and [API-06](API-06-manage-product-images.md) attaches images after creation.

## Design rationale

The generated product ID gives translations, category links, and images a stable reference. The SKU identifies the item to the editor, while the required English translation gives every product a displayable name. Committing product data before any upload lets the caller retry an image independently.

## Terms and state

- **SKU** is the normalized code assigned at creation and protected by database uniqueness.
- **Product translation** owns the name and optional description for one language.
- **Category assignment** links an existing category to the new product. A product may have zero assignments.

## Functional data flow

Request body → controller → validation and create command → SQL Server product, translation, and assignment records → created response.

## Normal sequence

1. Bind the request, trim and normalize the SKU, and validate fields and translation rows.
2. Verify that the selected category IDs exist.
3. Commit the product, translations, and assignments together.
4. Return the new ID and resource location. The caller can then upload images.

## Failure and recovery

- A validation failure leaves no product, translation, or assignment rows.
- If two requests create the same normalized SKU, the database admits one. The other returns the field-level conflict.
- A later image upload failure leaves the product available. The caller retries the image using the existing product ID.

## Worked examples

**Example** A request with SKU ` drill-18v `, price `0`, stock `0`, one English name, and an empty category list creates product `DRILL-18V`.

**Failure example** Creating `DRILL-18V` again with a different price returns `409`. The existing price and assignments remain unchanged.

## Acceptance criteria

- **AC1** — Create a product with a generated ID. Return `201` with ID, SKU, price, stock, translations, and assigned category IDs and names. Set `Location` to `/products/{id}`.
- **AC2** — Require a SKU of up to 64 ASCII letters, digits, hyphens, or underscores after trimming. Store it in uppercase. Enforce uniqueness across concurrent requests and return a `409` field error for duplicates.
- **AC3** — Require nonnegative price and nonnegative whole-number stock. Accept zero and report missing or invalid values by field.
- **AC4** — Require one English translation and allow one each in Macedonian and French. Require nonblank names, allow empty descriptions, and reject duplicate or unsupported languages.
- **AC5** — Treat omitted or null `categoryIds` as an empty list, collapse duplicate IDs, and reject unknown IDs with a `categoryIds` field error. Commit product data, translations, and assignments together.
- **AC6** — Create products without images. Attach images afterward under API-06.

## Configuration and operational limits

The SKU limit is 64 characters. English is required. Macedonian and French are optional. Translation names are limited to 200 characters and descriptions to 2,000. Price uses SQL Server `decimal(18,2)`. Values that would need rounding are rejected rather than silently changed. Image limits are defined in API-06.

## Exclusions and future work

Image uploads belong to API-06. Product modifications and SKU reuse after deletion belong to API-04.
