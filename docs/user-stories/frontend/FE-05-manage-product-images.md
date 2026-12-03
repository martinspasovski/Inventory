# FE-05 Manage product images

## User story and dependencies

As an editor, I want to attach images from the product form and see upload progress so I can recover from a failed upload without re-entering product data.

**Prerequisites** [FE-03](FE-03-create-edit-products.md) and [API-06](../api/API-06-manage-product-images.md).

## Functional data flow

Select files → click Save → save product → send one multipart request per file → show individual results.

## Acceptance criteria

- **AC1** — The create and edit forms let editors select files and remove them from the pending list before saving. A product can be saved with no images.
- **AC2** — One Save action saves product data first and uploads each queued file using the saved product ID. Each file shows pending, uploading with progress, succeeded, or failed status.
- **AC3** — If product data fails to save, retain selected files and leave the form open. If a file fails, leave the form open, show its error, and let the editor retry that file using the saved product ID. Successful files stay attached.
- **AC4** — The edit form lists and supports deleting uploaded images. Refresh the displayed gallery after successful changes. The first remaining image by ascending ID is the cover.
- **AC5** — Provide Back to inventory even after a failed upload. Warn before discarding pending files or unsaved form data.
- **AC6** — If the editor changes product fields after a partial save, the next Save updates the existing product before uploading failed or newly selected files. A per-file Retry sends only that file.
