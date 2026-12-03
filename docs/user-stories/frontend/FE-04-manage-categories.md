# FE-04 Manage categories

## User story and dependencies

As an editor, I want to create and rename categories so I can classify products without leaving the editor to add a missing category.

**Prerequisites** [FE-00](FE-00-frontend-workspace.md) and [API-05](../api/API-05-manage-categories.md). Inline creation also depends on [FE-03](FE-03-create-edit-products.md).

## Acceptance criteria

- **AC1** — Show a flat list of category names and provide create and rename actions.
- **AC2** — Show validation and duplicate-name errors inline and preserve the entered name on failure. Confirm a successful create or rename.
- **AC3** — From the product editor, create a category inline. On success, add and select it in the category multi-select without clearing form values.
- **AC4** — An inline-created category remains available on subsequent loads even when the editor leaves without saving the product.
