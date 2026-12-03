# API-04 Update and delete products

## User story and dependencies

As an inventory editor, I want to change or remove a product without accidentally overwriting someone else's edits.

**Endpoints** `PUT /products/{id}` and `DELETE /products/{id}`

**Parent feature** [Inventory API](README.md). **Prerequisites** [API-01](API-01-create-product.md) defines valid write data and [API-02](API-02-read-product.md) supplies the ETag. **Related** [API-06](API-06-manage-product-images.md) defines image cleanup.

## Design rationale

Replacing editable fields and collections together makes the submitted form the complete intended product state. An ETag allows the API to reject a write based on stale data even if another edit lands while the request is processing.

## Terms and state

- **Editable product state** comprises price, stock, category assignments, and translations.
- **Stale request** carries a token for an earlier editable product state.
- **Product deletion** removes the product and its owned records while retaining shared categories.

## Functional data flow

Product ID, If-Match, and optional update body → conditional command → SQL Server transaction → changed or deleted product, or an error.

## Normal sequence

1. Resolve the product and its current version and evaluate the request precondition.
2. For an update, validate the complete submitted state and replace the editable fields and collections. For deletion, remove the product and its owned metadata.
3. Save the mutation using EF Core's product row-version check.
4. For product deletion, attempt to remove the previously collected gallery files after the database save. Return `204` on success.

## Failure and recovery

- An update with invalid translations or unknown categories leaves the prior state intact.
- A missing or stale token prevents the write. To recover from a stale token, fetch the current representation and decide which changes to submit against the new ETag.
- If two writes race with the same token, the later stale write must not overwrite the committed change.

## Worked examples

**Example** Two editors read the same ETag. The first changes the categories and saves. The second tries to save with the original token and receives `412`.

**Normal example** Submitting the English translation and an empty category list clears all assignments and removes an existing French row omitted from the request.

## Acceptance criteria

- **AC1** — Return `204` after atomically replacing editable fields, category assignments, and translations. Require both collections. An empty category list clears assignments, and omitted optional translations are removed.
- **AC2** — Preserve product ID and SKU. Exclude SKU from update input and edit gallery images separately.
- **AC3** — Apply the create rules for price, stock, and translations. Require `categoryIds` on update, collapse duplicates, and reject unknown IDs. A failed update preserves prior data.
- **AC4** — Require `If-Match` for update and delete. Return `428` when missing and `412` when stale. Changed translations and category assignments advance the version. Gallery changes leave it valid.
- **AC5** — Delete with `204`, removing product-owned records and retaining shared categories. After saving the deletion, delete known gallery files if present. An unknown product with a supplied edit token and subsequent product lookups return `404`.
- **AC6** — Allow SKU reuse after deletion and assign the new product a new ID.

## Configuration and operational limits

Both product mutation endpoints require a quoted product ETag in `If-Match`. A list matches if it contains the current strong ETag. A missing header returns `428`, a stale or weak-only match returns `412`, and malformed or wildcard values return `400`. A no-op update returns `204` and retains the existing edit token and audit timestamps. Product validation limits follow API-01.

## Exclusions and future work

Image upload and individual image deletion are part of API-06. Whole-product deletion removes image metadata with the other product-owned rows and uses the same direct file deletion. Uploads that overlap a whole-product deletion are outside scope.
