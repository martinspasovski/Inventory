# API-03 Browse the inventory

## User story and dependencies

As a reviewer, I want to search and filter products and page through the results so I can find a product quickly.

**Endpoint** `GET /products?search=drill&categoryId=3&language=en&page=1&pageSize=20`

**Parent feature** [Inventory API](README.md). **Prerequisites** [API-01](API-01-create-product.md) for product data and category assignments. **Related** [API-05](API-05-manage-categories.md) supplies filter choices to clients. The language resolution in [API-02](API-02-read-product.md) and cover rule in [API-06](API-06-manage-product-images.md) apply to grid rows.

## Design rationale

Searching the resolved display name lets the reviewer understand why a row matched. Filtering before pagination produces a total for the full result set. Adding ID to the alphabetical sort makes equal names deterministic for unchanged data.

## Terms and state

- **Matching product** satisfies the active search and category filter.
- **Total count** is the number of matching products across pages.
- **Page** is a one-based slice of the sorted result set.

## Functional data flow

Grid query parameters → list query → SQL Server translation resolution, filtering, count, sorting, and paging → grid response.

## Normal sequence

1. Read search, category, language, and page parameters, applying defaults where omitted.
2. Resolve the display name from the requested translation or English.
3. Apply the search and category predicates and count matching products.
4. Sort the matching products, select the requested page, and project its category labels and cover URLs.

## Failure and recovery

- No matches and out-of-range pages both return an empty list. A nonzero total distinguishes an out-of-range page.
- Invalid paging or language parameters return field-level validation errors. The caller can correct the query and request a new page.

## Worked examples

**Example** If category 3 is Power Tools, searching for `drill` within category 3 includes a product with SKU `DRILL-18V` even if its displayed name lacks the search term.

**Recovery example** Page 3 is requested after deletions reduce a 20-row grid to 24 matching products. The response contains no items and reports 24 total, so the caller can request page 2.

## Acceptance criteria

- **AC1** — Return `200` with `items`, `page`, `pageSize`, and `totalCount`. Each item includes `id`, the localized `name`, `sku`, `categories` as ID and name pairs, `price`, `quantityInStock`, and `coverImageUrl`. The cover URL is `null` when the product has no images.
- **AC2** — Trim search and ignore blank input. Match literal case-insensitive substrings of the displayed name, including fallback, or SKU.
- **AC3** — Combine search with the optional category filter. Count and return each matching product once.
- **AC4** — Resolve language, filter, count, and sort in SQL Server before paging. Sort by displayed name, then product ID.
- **AC5** — Default to page 1 and 20 rows, with a maximum page size of 100. Beyond the last page, return no items and the matching total.

## Query validation

- Return `400` for a page below 1, a page size outside 1–100, an unsupported language, or a value that cannot be bound to an integer parameter. An integer category ID with no matches returns an empty page.

## Configuration and operational limits

Defaults are English, page 1, and 20 items. The maximum requested page size is 100. One optional flat category filter is supported.

## Exclusions and future work

Full-text search and category hierarchies are outside scope. Returning to page 1 after creation and preserving active filters are frontend behaviors.
