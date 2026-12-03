# API-06 Manage product images

## User story and dependencies

As an inventory editor, I want to attach and remove product pictures so reviewers can identify products visually.

**Endpoints** `POST /products/{id}/images`, `GET /products/{id}/images/{imageId}`, and `DELETE /products/{id}/images/{imageId}`

**Parent feature** [Inventory API](README.md). **Prerequisites** [API-01](API-01-create-product.md) supplies a saved product ID, and the API has configured image storage. **Related** [API-02](API-02-read-product.md) lists images, [API-03](API-03-browse-inventory.md) reads the cover, and [API-04](API-04-update-delete-product.md) removes images when deleting a product.

## Design rationale

One file per request gives each upload an independent result and lets the frontend display progress and retry a failed file. SQL Server owns metadata, while local storage holds the bytes. ID order determines the cover without an editable ordering field.

## Terms and state

- **Image metadata** contains the image ID, product ID, and server-generated storage reference.
- **Cover** is the saved image with the smallest ID for the product.
- **Failed upload** is a file request that produced no image visible in product reads.

## Functional data flow

Multipart file and product ID → file size check → local file storage → product and capacity check → SQL Server metadata → image URL. The read endpoint uses the metadata to locate and serve the file.

## Normal sequence

1. Check that the multipart request contains one nonempty file within the configured size limit.
2. Store the uploaded bytes under a server-generated key. Record the supplied media type when it fits the metadata column. Use `application/octet-stream` when it is blank or longer than 64 characters.
3. Check that the product exists and its gallery is below the configured capacity. Persist the metadata and return the image URL.
4. For removal, delete the image metadata, then delete the file from disk if it exists.

## Failure and recovery

- Reject missing, empty, or oversized uploads before storing a file. If the product is missing or its gallery is full, attempt to remove the newly written file. Neither rejection creates image metadata.
- If a file write fails, attempt to remove the partial file. If the database write fails, look up the storage key. Return the existing image if the write committed. Otherwise, delete the file if no metadata was saved. If SQL Server is unavailable during that lookup, log the failure and retain the file for manual review.
- A missing disk file does not block deletion. If the file cannot be deleted after metadata removal, the API logs its storage key for manual cleanup.

## Worked examples

**Normal example** A product has images 4 and 7. Removing image 4 deletes its record and file and makes image 7 the cover. **Recovery example** The first upload succeeds and the next exceeds the size limit. The editor can retry only the failed upload with a smaller file.

## Acceptance criteria

- **AC1** — Accept one nonempty multipart file for an existing product. Reject uploads that exceed the file limit or target a gallery already at capacity. The defaults are 5 MiB per file and eight images per product.
- **AC2** — Return `201` with `id` and `url` after saving the file and its SQL Server metadata. Send the same URL in `Location`.
- **AC3** — An upload rejection leaves the product and earlier images available and adds no image to product reads.
- **AC4** — Serve the stored bytes with the recorded media type. Return `404` for missing metadata, a missing file, or an image owned by another product.
- **AC5** — Delete the metadata, attempt to remove the file from disk if present, and return `204`. Product deletion does the same for its gallery. Return `404` if an individual image does not belong to the specified product.
- **AC6** — Product details list images in ascending ID order and use the lowest remaining ID as the cover.

## Upload error statuses

- Use `400` for a missing or empty file or multiple files, `404` for an unknown product, `409` when the gallery is full, and `413` for an oversized file or request. Requests that do not use `multipart/form-data` return `415`.

## Configuration and operational limits

The default storage path is `App_Data/product-images`, relative to the API content root. Set `ImageStorage:Path`, `ImageStorage:MaximumFileMebibytes`, and `ImageStorage:MaximumImages` in configuration. The path is required and both limits must be positive. The defaults are 5 MiB per file and eight images per product. The multipart field is named `file`. Capacity is checked before the database insert. Simultaneous uploads can pass the same check.

## Exclusions and future work

Upload and deletion require no edit token. Concurrent uploads during whole-product deletion are outside scope, along with file-type checks, content inspection, image decoding, background cleanup, gallery reordering, and explicit cover selection. Upload progress and post-upload navigation belong to the frontend.
