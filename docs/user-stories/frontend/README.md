# Inventory frontend user stories

The Angular frontend is an English-language workspace for browsing and editing the inventory. See the [HTTP contracts](../../API.md) and [API stories](../api/README.md).

| Story | Scope |
|---|---|
| [FE-00 Set up the frontend workspace](FE-00-frontend-workspace.md) | Angular shell, routing, and API integration |
| [FE-01 Browse inventory](FE-01-browse-inventory.md) | Product grid, search, category filter, and pagination |
| [FE-02 View a product](FE-02-view-product.md) | Product details and gallery |
| [FE-03 Create and edit products](FE-03-create-edit-products.md) | Shared form, translations, validation, and save flow |
| [FE-04 Manage categories](FE-04-manage-categories.md) | Flat category list, create, rename, and inline creation |
| [FE-05 Manage product images](FE-05-manage-product-images.md) | Image selection, upload progress, retry, and removal |
| [FE-06 Delete a product](FE-06-delete-product.md) | Confirmation, edit token, and return to the grid |

FE-00 provides the workspace foundation. FE-03 defines record saving, and FE-04 and FE-05 extend the same editor with inline category creation and gallery management.
