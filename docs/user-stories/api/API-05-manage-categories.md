# API-05 Manage categories

## User story and dependencies

As an inventory editor, I want to create and rename categories so I can organize products and filter the inventory.

**Endpoints** `GET /categories`, `POST /categories`, and `PUT /categories/{id}`

**Parent feature** [Inventory API](README.md). **Prerequisites** Category persistence and a database-backed case-insensitive uniqueness rule. **Related** [API-01](API-01-create-product.md) and [API-04](API-04-update-delete-product.md) assign categories, and [API-03](API-03-browse-inventory.md) filters on category IDs.

## Design rationale

Independent category records let editors rename a label once and keep product assignments consistent. A flat catalog supports the agreed grid filtering and multi-select without ancestor or descendant matching rules.

## Terms and state

- **Category ID** is the stable reference stored in product assignments.
- **Display name** is the trimmed label shown in every product language.
- **Inline category creation** commits an independent category the editor can immediately select in the product form.

## Functional data flow

List request → category read query → catalog response. Create or rename request → validation and category command → SQL Server → new category or rename confirmation.

## Normal sequence

1. Load the category list when a caller needs choices.
2. Validate and trim a submitted name, then create the category or update the label for the existing ID.
3. Commit the change. Creation returns the new ID, and later reads show the current name.

## Failure and recovery

- Return `400` with a `name` field error for missing, blank, or overlong names. Return `409` with a `name` field error for duplicates. Rejected changes leave the catalog intact.
- Renaming an unknown ID returns `404`. The caller can refresh the category list.
- Canceling a product form after inline creation leaves the committed category available to future product forms.

## Worked examples

**Example** Creating ` power tools ` conflicts with an existing `Power Tools` category. Renaming that existing category to `POWER TOOLS` preserves its assignments.

**Normal example** An editor creates `Drills` from the product form and cancels the product. The next category list still contains `Drills`.

## Acceptance criteria

- **AC1** — Return `200` with category IDs and display names, ordered by name and then ID.
- **AC2** — Require a nonblank trimmed name. Return `201` with the new ID and name.
- **AC3** — Rename with `204` and preserve category ID and assignments. Return `404` for an unknown category.
- **AC4** — Enforce case-insensitive name uniqueness. Return a `409` name error for duplicates and accept a case-only rename of the same category.
- **AC5** — Keep categories flat with one display name across languages. Inline creation persists independently of the product save.

## Configuration and operational limits

Category names are required after trimming, limited to 200 characters, and compared case-insensitively for uniqueness. Each category has one label across languages.

## Exclusions and future work

Category deletion, translations, and parent-child hierarchies are outside scope.
