# API-02 Read product details

## User story and dependencies

As a reviewer or editor, I want to read a product and its translations so I can see the description in my chosen language or load the edit form.

**Endpoint** `GET /products/{id}?language=mk`

**Parent feature** [Inventory API](README.md). **Prerequisites** [API-01](API-01-create-product.md) and its persisted product records. **Related** [API-04](API-04-update-delete-product.md) consumes the edit token. [API-06](API-06-manage-product-images.md) defines gallery state.

## Design rationale

One product response supports both details and editing. The resolved language identifies the row to display, and the full translation collection supplies the editor's dynamic rows. Whole-row fallback keeps a name and description in the same language.

## Terms and state

- **Requested language** is the language supplied by the caller.
- **Resolved language** is the saved translation selected for display.
- **ETag** is the product edit token for conditional updates and deletes.

## Functional data flow

Product ID and requested language → product read query → SQL Server projection of product, translations, categories, and image metadata → details response and ETag.

## Normal sequence

1. Load the saved product by ID.
2. Resolve the requested translation or the English fallback.
3. Return the product fields, all translation rows, category assignments, ordered gallery, and edit token.

## Failure and recovery

- An unknown or deleted product ID returns `404`. The caller can return to the grid and select another product.
- A missing optional translation resolves to English during the same read. An existing translation with an empty description stays empty.

## Worked examples

**Example** A product saved in English and Macedonian returns both rows to the caller. A request for French resolves to English. A request for Macedonian uses the Macedonian row even if its description is empty.

**Failure example** A link points to deleted product 42. The request returns `404` instead of a stale product representation.

## Acceptance criteria

- **AC1** — Return `200` with ID, SKU, price, stock, assigned category IDs and names, all translations, and gallery. Return `404` for an unknown product.
- **AC2** — Return `resolvedLanguageCode`. Use English when the language is omitted or blank, or when the requested supported translation is missing.
- **AC3** — Resolve a whole translation. Preserve an empty description on the selected row.
- **AC4** — Return gallery IDs and URLs in ascending ID order. Set `coverImageUrl` to the first gallery URL, or `null` for an empty gallery.
- **AC5** — Return the product `ETag` for conditional updates and deletes and set `Cache-Control: no-store`.

## Configuration and operational limits

English is the default language. Macedonian and French are supported. Language codes are case-insensitive. An unsupported language code returns `400` with a `language` field error.

The product edit ETag is derived from the SQL Server row version on the product. Gallery metadata has independent state and does not change the product's edit token. API-04 must advance the product row version in the same transaction as changes to translations or category assignments.

## Exclusions and future work

The grid uses its own paginated response in API-03. The edit workflow can use this response without a separate edit endpoint. Image upload and file serving belong to API-06.
