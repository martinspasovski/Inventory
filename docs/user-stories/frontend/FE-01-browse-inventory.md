# FE-01 Browse inventory

## User story and dependencies

As an editor, I want to search, filter, and page through products so I can find the item I need.

**Prerequisites** [FE-00](FE-00-frontend-workspace.md), [API-03](../api/API-03-browse-inventory.md), and [API-05](../api/API-05-manage-categories.md).

## Functional data flow

URL query parameters → product list request → results and matching total → grid and page controls.

## Acceptance criteria

- **AC1** — Show product name, SKU, categories, price, stock, and the cover if available. Provide entry points to view a product and create one.
- **AC2** — Search by displayed product name or SKU and combine search with one optional category filter. Request filtering and paging from the API. Changing search or category resets to page 1.
- **AC3** — Default to page 1 with 20 items and use the matching total to render pagination. Store search, category, and page in the URL so refresh and return navigation restore the grid.
- **AC4** — Show distinct loading, empty, and error states. Let the editor retry a failed load. If a deletion empties a page and earlier results remain, move to the last available page.
