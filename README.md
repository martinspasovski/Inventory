# Inventory

Inventory is a product catalog and stock management application. Its API supports product management, category management, translations, and product galleries. The Angular workspace opens on the product grid with server-side search, category filtering, and pagination.

## Default language and translations

**English (`en`) is the default locale and language.** Every product requires an English translation. Macedonian (`mk`) and French (`fr`) are optional. For demo purposes, translations cover product names and descriptions. Categories have one display name across languages, and the planned interface uses English.

Product details and search use English when `language` is omitted or blank. If a product lacks the requested translation, the API uses its English translation. For example, a request for French still displays a product that has only English and Macedonian translations. If a French translation exists with an empty description, the API keeps that description empty. Unsupported language codes return `400`.

Each product can have one translation per language. Each translation needs a nonblank name of up to 200 characters and can include a description of up to 2,000 characters.

## Business rules

| Area | Rules |
|---|---|
| SKU | Required at creation and fixed for the life of the product. The API trims it, stores it in uppercase, and permits up to 64 ASCII letters, digits, hyphens, or underscores. SKUs are unique among existing products and can be reused after deletion. |
| Price and stock | Both are required and accept zero. Price is nonnegative and stored as `decimal(18,2)`. Values that require rounding are rejected. Stock is a nonnegative whole number. |
| Categories | A product can have zero or more categories from a flat catalog. Category names are trimmed and unique case-insensitively. Renaming preserves the category ID and its product assignments. |
| Product changes | An update replaces price, stock, categories, and translations together. Send both collections on every update. An empty category list clears assignments, and omitted optional translations are removed. Product updates and deletes require the current edit `ETag`. |
| Search and paging | Search matches a case-insensitive substring of the displayed product name or SKU and combines with one optional category filter. SQL Server sorts by displayed name and product ID before paging. Defaults are page 1 and 20 items. |
| Gallery | A product can be saved without images. Files are attached separately, with defaults of 5 MiB per file and eight images per product. The lowest image ID is the cover. Failed uploads can be retried with the same product ID. Gallery changes preserve the product edit token. |
| Audit timestamps | The API sets `CreatedOn` and `ModifiedOn` in UTC. A change advances `ModifiedOn` and preserves `CreatedOn`. |

## Solution topology

```text
Inventory/
├── Inventory.sln
├── src/
│   ├── Inventory.Api/
│   ├── Inventory.Application/
│   ├── Inventory.Domain/
│   └── Inventory.Infrastructure/
├── tests/
│   └── Inventory.Api.Tests/
├── web/
├── compose.yaml
└── docs/
    └── user-stories/
```

| Project | Responsibility |
|---|---|
| `Inventory.Api` | ASP.NET Core .NET 9 controllers, HTTP contracts, Mapperly mappings, Problem Details, dependency registration, and OpenAPI documentation. |
| `Inventory.Application` | Feature-specific CQRS commands, queries, handlers, FluentValidation rules, and repository interfaces. |
| `Inventory.Domain` | Product, translation, category, category assignment, and image entities, business invariants, and the shared `IAuditedEntity` interface. |
| `Inventory.Infrastructure` | EF Core with SQL Server, migrations, repository implementations, audit timestamps, and local image storage. |
| `Inventory.Api.Tests` | HTTP integration tests that use an isolated SQL Server database. |
| `web/` | Angular workspace shell, feature routes and HTTP clients, and the Angular Material theme. |

Controllers call the application handlers for each use case. Application and Domain are independent of ASP.NET Core and EF Core. Infrastructure handles persistence, and API composes the application at startup.

## Architecture decisions

### Clean Architecture and feature folders

The solution separates HTTP, use cases, domain rules, and persistence into four projects. Within `Inventory.Application`, code is organized by feature and use case, such as `Products/List`, `Products/Create`, and `Products/Update`. Each use case keeps its handler and related request or validation code close together. `Program.cs` wires up the application and infrastructure through service collection extensions.

### CQRS with direct handler calls

Command Query Responsibility Segregation (CQRS) gives reads and writes their own handlers. The product grid query returns a page shaped for display, with language fallback, search, category filtering, and paging applied in SQL Server. Product commands validate the requested change and coordinate the write through a repository. Both paths use the same SQL Server database. Controllers receive handlers through dependency injection and call them directly, so this separation works without MediatR or a dispatch pipeline.

### Controllers, mapping, and validation

ASP.NET Core controllers handle routes, request binding, and HTTP responses. Mapperly generates mappings between HTTP contracts and application models. Application handlers invoke FluentValidation for input rules such as required fields and field lengths. Domain entities enforce business invariants, and SQL Server constraints protect persisted data such as SKU uniqueness. API exception handlers translate application errors into HTTP Problem Details.

### Repositories and EF Core

Repository interfaces live alongside the features that use them and expose operations tailored to those use cases. Infrastructure implements the interfaces with EF Core, owns migrations, and sets UTC audit timestamps through a save interceptor. Products and flat categories use a join entity so editors can assign several categories to a product. Product updates and deletes use an edit `ETag` to detect stale edits.

### Product data and gallery uploads

SQL Server stores product data and image metadata. The local file system stores image bytes. Gallery uploads use a separate multipart request per file after the product is saved. That lets the frontend show per-file progress and retry a failed upload using the existing product ID. Gallery actions use image IDs and leave the product edit token unchanged.

## API data flow

```mermaid
flowchart TD
    client["HTTP client or Swagger UI"] --> controllers["ASP.NET Core controllers"]
    controllers --> products["Products<br/>Create, list, view, update, delete"]
    controllers --> categories["Categories<br/>List, create, rename"]
    controllers --> gallery["Product gallery<br/>Upload, read, delete"]
    controllers --> health["Database readiness"]

    products -->|"Read or write through EF Core"| sql[("SQL Server")]
    categories -->|"Read or write through EF Core"| sql
    gallery -->|"Read or write image metadata"| sql
    health -->|"Check the connection"| sql

    gallery -->|"Store, stream, or remove files"| disk["Local image storage"]
    products -->|"Remove gallery files after product deletion"| disk
```

An image upload writes the file first, saves its metadata in SQL Server, and returns the image URL. An image read looks up the metadata before streaming the file. Deleting an image or product saves the database deletion before removing the associated files.

## Local development

> [!NOTE]
> The API runs on [HTTPS port 5555](https://localhost:5555) and the Angular frontend runs on [HTTP port 5556](http://localhost:5556). The Angular dev server forwards `/api` requests to the API using `web/proxy.conf.json`.

Install Docker with Compose, an SDK that can target .NET 9, the ASP.NET Core 9 runtime, and the EF Core CLI (`dotnet-ef`). From the directory containing `Inventory.sln`, start SQL Server:

```powershell
docker compose up -d
docker compose logs sqlserver
```

Once SQL Server is ready for client connections, apply the migrations and start the API:

```powershell
dotnet ef database update --project src/Inventory.Infrastructure --startup-project src/Inventory.Api -- --environment Development
dotnet run --project src/Inventory.Api
```

Open [Swagger UI](https://localhost:5555/swagger/index.html) or check [database readiness](https://localhost:5555/health/database). The IDE launch profile also opens Swagger in Development.

Compose binds SQL Server to `127.0.0.1:1433` and retains database files in the named volume. The matching connection is already in `src/Inventory.Api/appsettings.Development.json`. Local startup needs no `.env` file or user secrets. The checked-in credentials are for this local Docker database only.

EF Core creates the `Inventory` database and seeds **Tools** (ID 1) and **Safety Equipment** (ID 2). The API stores image bytes in the directory configured by `ImageStorage:Path`, which defaults to `App_Data/product-images` under the API content root. SQL Server stores image metadata.

### Angular workspace

With the API running, open a second terminal in the solution directory. Use Node.js 22.22.3+, 24.15.0+, or 26+ on a supported release line.

```powershell
cd web
npm ci
npm start
```

From `web/`, run `npm run build` for a production bundle or `npm test -- --watch=false` for the frontend tests.

## Tests

With the Compose SQL Server running, run the full suite from the solution directory. The command reuses the Development connection string. SQL Server tests create and remove their own temporary databases.

```powershell
$settings = Get-Content -Raw src/Inventory.Api/appsettings.Development.json | ConvertFrom-Json
$env:INVENTORY_TEST_SQL_CONNECTION = $settings.ConnectionStrings.Inventory
dotnet test Inventory.sln --configuration Release
```

When `INVENTORY_TEST_SQL_CONNECTION` is unset, tests that require SQL Server are skipped.

## API documentation

See the [Inventory API reference](docs/API.md) for routes, request models, valid and rejected JSON examples, and multipart uploads.

## Planned frontend workflow

The English-language Angular form will let editors enter product details, select gallery images, and click **Save** once. It will save the product first, then use the product ID to upload each selected image in a separate request with its own progress and result.

If an image upload fails, the form will stay open so the editor can retry that file using the existing product ID. The product and successful uploads remain saved.

## API stories

See the [API story index](docs/user-stories/api/README.md) for API behavior, dependencies, and acceptance criteria.

## Frontend stories

See the [frontend story index](docs/user-stories/frontend/README.md) for the planned Angular workspace, editor workflows, and acceptance criteria.
