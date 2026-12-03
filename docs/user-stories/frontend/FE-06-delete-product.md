# FE-06 Delete a product

## User story and dependencies

As an editor, I want to confirm before deleting a product so I can avoid accidental removals.

**Prerequisites** [FE-02](FE-02-view-product.md) and [API-04](../api/API-04-update-delete-product.md).

## Acceptance criteria

- **AC1** — Offer Delete from a product’s details and ask for confirmation identifying the product. Cancelling leaves the record unchanged.
- **AC2** — Send the current edit ETag with the delete request. If the record changed, keep the screen open and let the editor reload before trying again.
- **AC3** — On success, show a confirmation and return to the grid with its previous search, category, and page. If that page became empty, show the last available page.
- **AC4** — On a request failure, show an actionable error and keep the product visible so the editor can retry.
