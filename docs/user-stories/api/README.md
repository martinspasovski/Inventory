# Inventory API user stories

These stories describe the current API, its dependencies, failure behavior, and acceptance criteria.

| Story | Scope |
|---|---|
| [API-00 Create the Inventory solution](API-00-create-solution.md) | Project topology, dependencies, local SQL Server setup, and test foundation |
| [API-01 Create a product](API-01-create-product.md) | SKU, product validation, categories, and translations |
| [API-02 Read product details](API-02-read-product.md) | Translation fallback, gallery, and edit token |
| [API-03 Browse the inventory](API-03-browse-inventory.md) | Search, category filtering, and pagination |
| [API-04 Update and delete products](API-04-update-delete-product.md) | Replacement semantics, stale edits, and removal |
| [API-05 Manage categories](API-05-manage-categories.md) | List, create, and rename flat categories |
| [API-06 Manage product images](API-06-manage-product-images.md) | Upload, serve, remove, and determine the cover |

## Shared API conventions

- API-00 provides the project foundation for API-01 through API-06.
- The local API runs without login or JWT.
- Controllers expose resource routes and call CQRS handlers directly. The solution uses domain entities, Mapperly, FluentValidation, repositories, and EF Core with SQL Server.
- Validation errors use HTTP `400` with field-level Problem Details where the caller can fix an input. Uniqueness conflicts use `409` with a field error. Missing resources use `404`.
- Categories are flat, and a product can belong to multiple categories.
- All persisted domain entities follow the [shared identity, audit, and indexing requirements](entity-persistence.md).
- Product details and listing return `400` for an unsupported language. [API-06](API-06-manage-product-images.md) lists upload error responses.
