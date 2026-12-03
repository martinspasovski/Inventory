# FE-02 View a product

## User story and dependencies

As an editor, I want to see product details and images so I can review an inventory item before changing it.

**Prerequisites** [FE-01](FE-01-browse-inventory.md) and [API-02](../api/API-02-read-product.md). **Related** [API-06](../api/API-06-manage-product-images.md).

## Acceptance criteria

- **AC1** — Open a product from the grid or a direct link. Show its English name and description, SKU, price, stock, and assigned categories.
- **AC2** — Display available images in ascending ID order with the first as the cover. Show an empty gallery state when there are no images.
- **AC3** — Provide an edit action and a Back to inventory action that restores the grid’s search, category, and page when opened from it.
- **AC4** — Distinguish loading, a missing product, and a request failure. Offer retry for request failures and a way back to inventory.
