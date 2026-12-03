# FE-03 Create and edit products

## User story and dependencies

As an editor, I want one product form for creating and editing inventory records so I can manage the product and its translations in one place.

**Prerequisites** [FE-01](FE-01-browse-inventory.md), [API-01](../api/API-01-create-product.md), [API-02](../api/API-02-read-product.md), and [API-04](../api/API-04-update-delete-product.md). **Related** [FE-04](FE-04-manage-categories.md) and [FE-05](FE-05-manage-product-images.md).

## Functional data flow

Form → client validation → product command → field errors or saved product → gallery uploads if queued → return navigation.

## Acceptance criteria

- **AC1** — A shared form accepts SKU on create and shows it as read-only on edit. Capture price, stock, and zero or more existing categories with a multi-select.
- **AC2** — Start creation with one English translation row. On edit, load every stored translation. Let editors add or remove optional Macedonian and French rows, with one row per language and a required English name.
- **AC3** — Show field errors inline, including API validation errors and SKU conflicts. Preserve the user’s values on failure and prevent duplicate submissions while saving.
- **AC4** — For an edit, send both the category and translation collections plus the current edit ETag. If the API rejects a stale edit, keep values visible and offer a way to reload the latest record.
- **AC5** — Provide Back to inventory and warn before leaving with unsaved changes. After a successful create and any queued uploads, return to page 1 with the grid’s active search and category filter preserved. A failed save keeps the editor on the form.
