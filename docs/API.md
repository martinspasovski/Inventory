# Inventory API reference

The examples use `http://localhost:5080`. In Development, use [Swagger UI](http://localhost:5080/swagger/index.html) to try requests or read the [OpenAPI document](http://localhost:5080/openapi/v1.json). The local API requires no login or JWT.

| Method | Route | Request | Success |
|---|---|---|---|
| GET | `/health/database` | No body | `200` with `databaseAvailable: true` |
| GET | `/products` | Optional query parameters | `200` with a page of products |
| POST | `/products` | Create product JSON | `201` with the product and its `Location` |
| GET | `/products/{id}` | Optional `language` query parameter | `200` with details and the edit `ETag` |
| PUT | `/products/{id}` | Update product JSON and `If-Match` | `204` |
| DELETE | `/products/{id}` | `If-Match`. No body | `204` |
| GET | `/categories` | No body | `200` with category IDs and names |
| POST | `/categories` | Category name JSON | `201` with the new category |
| PUT | `/categories/{id}` | Category name JSON | `204` |
| POST | `/products/{id}/images` | One multipart `file` | `201` with image ID and URL |
| GET | `/products/{id}/images/{imageId}` | No body | `200` with the stored bytes |
| DELETE | `/products/{id}/images/{imageId}` | No body | `204` |

Use `Content-Type: application/json` for product and category request bodies. The rejected JSON examples below are syntactically valid JSON that fails the API's rules. Malformed JSON such as `{"price": }` also returns `400`. Database readiness returns `503` if the configured database cannot be reached.

## Product request models

| Field | Create | Update | Rules |
|---|---|---|---|
| `sku` | Required string | Outside the request model | Trimmed, uppercased, and unique. Up to 64 ASCII letters, digits, hyphens, or underscores. |
| `price` | Required number | Required number | Nonnegative, within `decimal(18,2)`. The API rejects values that would require rounding. |
| `quantityInStock` | Required integer | Required integer | Nonnegative. Zero is valid. |
| `translations` | Required array | Required array | Requires an English entry and accepts one entry per supported language. |
| `categoryIds` | Optional integer array | Required integer array | Each ID must exist. On create, omitted or null means no categories. On update, use `[]` to clear assignments. |

Each item in `translations` has a required `languageCode` (`en`, `mk`, or `fr`), a required nonblank `name` up to 200 characters, and an optional `description` up to 2,000 characters.

## Create a product

**Valid request — `POST /products`**

```json
{
  "sku": "drill-18v",
  "price": 49.99,
  "quantityInStock": 0,
  "translations": [
    {
      "languageCode": "en",
      "name": "Cordless drill",
      "description": "Includes a battery."
    },
    {
      "languageCode": "mk",
      "name": "Безжична дупчалка"
    }
  ],
  "categoryIds": [1]
}
```

The API stores the SKU as `DRILL-18V` and returns `201 Created`. Follow the `Location` header to read the new product. Submitting the same SKU again returns `409` with a `sku` field error.

**Rejected request — `400 Bad Request`**

```json
{
  "sku": "drill 18v",
  "price": -1,
  "quantityInStock": -2,
  "translations": [
    {
      "languageCode": "fr",
      "name": "Perceuse sans fil"
    }
  ]
}
```

The SKU contains a space, price and stock are negative, and the required English translation is missing. Omitting `categoryIds` is valid on create.

## Read and browse products

`GET /products/{id}?language=mk` returns all saved translations, `resolvedLanguageCode` for display, category assignments, ordered gallery metadata, and `coverImageUrl`. A missing cover is returned as `null`. An unknown product returns `404`.

| Query parameter for `GET /products` | Type | Behavior |
|---|---|---|
| `search` | String | Case-insensitive literal substring of the displayed product name or SKU. Blank input is ignored. |
| `categoryId` | Integer | Include products assigned to this category. Omit it to search all categories. |
| `language` | String | `en`, `mk`, or `fr`. Defaults to `en` and falls back to English if the requested translation is missing. |
| `page` | Integer | Starts at 1 and defaults to 1. |
| `pageSize` | Integer | Defaults to 20. Accepts 1–100. |

**Valid query** — `GET /products?search=drill&categoryId=1&language=en&page=1&pageSize=20`

The response has `items`, `page`, `pageSize`, and `totalCount`. Results are sorted by displayed name and then ID. A page past the end returns an empty `items` array and the matching total.

**Rejected query** — `GET /products?language=de&page=0&pageSize=101` returns `400` with field errors for those three parameters.

## Update or delete a product

Read the product first and copy its quoted `ETag` into the `If-Match` header on `PUT /products/{id}` or `DELETE /products/{id}`. Example header format is `If-Match: "AAAAAAAAB9E="`. Use the value returned for your product. A missing header returns `428`, a stale token returns `412`, and a malformed header or wildcard returns `400`. Reload the product before retrying a stale edit.

**Valid request — `PUT /products/{id}` with the current token**

```json
{
  "price": 54.99,
  "quantityInStock": 12,
  "translations": [
    {
      "languageCode": "en",
      "name": "Cordless drill kit",
      "description": "Includes a battery and charger."
    }
  ],
  "categoryIds": []
}
```

This replaces the editable fields, clears category assignments, and removes any optional translation omitted from the request. The SKU stays fixed. The API returns `204 No Content`.

**Rejected request — `400 Bad Request` with the current token**

```json
{
  "price": 54.999,
  "quantityInStock": 12,
  "translations": [
    {
      "languageCode": "en",
      "name": " "
    }
  ]
}
```

The price would require rounding, the English name is blank, and the required `categoryIds` array is missing.

`DELETE /products/{id}` uses the same header and takes no JSON body. On success, the API returns `204` and removes the product and its owned records. Shared categories remain available.

## Manage categories

`POST /categories` and `PUT /categories/{id}` both take a JSON object with a required `name` string. The API trims names, limits them to 200 characters, and enforces case-insensitive uniqueness.

**Valid request — create with `POST /categories`**

```json
{
  "name": "Drills"
}
```

To rename it, send `{"name":"Hand drills"}` to `PUT /categories/{id}` using the ID returned by creation. Renaming returns `204` and preserves the category ID and its product assignments.

**Rejected request — `400 Bad Request`**

```json
{
  "name": " "
}
```

Creating a category named ` tools ` returns `409` when the seeded **Tools** category exists. The response includes a field-level Problem Details error.

```json
{
  "title": "Category name already exists.",
  "status": 409,
  "errors": {
    "name": ["This category name is already in use."]
  }
}
```

## Manage product images

Upload one file as the `file` field of a multipart request. Replace `42` with a saved product ID and use a local file path.

```powershell
curl.exe -i -F "file=@./drill.jpg" http://localhost:5080/products/42/images
```

The API stores bytes as supplied. Configure the default 5 MiB file limit and eight-image gallery limit through `ImageStorage:MaximumFileMebibytes` and `ImageStorage:MaximumImages`. A missing, empty, or additional file returns `400`, a full gallery returns `409`, and an oversized file returns `413`. A JSON request to this multipart endpoint returns `415`.

`201 Created` includes the image's `id` and `url`, with the same URL in the `Location` header. Use `GET` on that URL to read the file or `DELETE` to remove it. An unknown product or image returns `404`. Deletion removes the database metadata and then deletes the local file if present. Disk errors are logged for manual cleanup. Image uploads and deletes require no `If-Match` header.
