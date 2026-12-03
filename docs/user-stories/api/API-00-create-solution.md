# API-00 Create the Inventory solution

## User story and dependencies

As an Inventory developer, I want a standalone solution with a runnable controller-based API and clear project boundaries so I can implement product, category, and gallery features in a consistent place.

**Parent feature** [Inventory API](README.md). **Prerequisites** An SDK that can target .NET 9, the ASP.NET Core 9 runtime, and a local SQL Server instance or container. **Dependent stories** API-01 through API-06.

## Design rationale

Use four backend projects to keep domain rules, use cases, persistence, and HTTP concerns independently readable. Organize commands and queries by use case. Controllers call injected handlers directly. `AddInventoryApplication()` registers application handlers and validators, and `AddInventoryPersistence()` registers SQL Server persistence.

## Terms and state

- **Domain entity** holds business state and invariants. Every persisted entity follows the [shared identity, audit, and indexing requirements](entity-persistence.md).
- **Command** changes inventory state. **Query** returns a read model.
- **Repository interface** gives Application the persistence operations needed by a use case. Infrastructure implements these operations using EF Core.

## Functional data flow

Angular client → API controller → command or query handler → repository → EF Core → SQL Server.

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
└── README.md
```

| Project | Owns | Project references |
|---|---|---|
| `Inventory.Domain` | Entity types, domain invariants, and `IAuditedEntity` | — |
| `Inventory.Application` | Feature folders for commands, queries, handlers, FluentValidation validators, read models, and repository interfaces | Domain |
| `Inventory.Infrastructure` | SQL Server EF Core context, entity configurations, migrations, audit timestamp handling, and repository implementations | Application, Domain |
| `Inventory.Api` | REST controllers, HTTP request and response models, Mapperly mappings, Problem Details, and dependency registration | Application, Infrastructure |
| `Inventory.Api.Tests` | HTTP and SQL Server integration test setup and tests | API |
| `web/` | Angular application location | Communicates with the API over HTTP |

Keep EF Core types inside Infrastructure. Give repositories feature-specific interfaces and keep query execution and projection inside the adapter. App-level validators handle input rules, while the API maps their failures to field-level Problem Details.

## Normal sequence

1. Create the solution and project references under the Inventory root.
2. Register controllers, application services, API mappings, validation, and SQL Server persistence through the API host.
3. Document how to configure the connection string, start SQL Server, prepare the database when feature migrations exist, and run the API.
4. Build the solution and start the API using the documented instructions.

## Failure and recovery

- If the SQL Server connection cannot be opened during database setup, diagnose the instance and connection configuration and rerun setup once corrected.
- If a dependency points in the wrong direction, move the implementation to its owning project and retain the necessary interface in Application.
- Use matching development-only settings in Compose and `appsettings.Development.json`. Compose exposes SQL Server on localhost. Configure any other SQL Server instance separately.

## Worked examples

**Normal example** A developer starts SQL Server with Compose, applies the migrations using the Development connection in `appsettings.Development.json`, and launches the API. Swagger opens from the IDE launch profile, and `GET /health/database` returns `200`.

**Recovery example** The configured SQL Server instance is stopped. The database setup fails, then succeeds after the reviewer starts the instance and reruns setup.

## Acceptance criteria

- **AC1** — Build `Inventory.sln` with four .NET 9 backend projects and the API test project.
- **AC2** — Follow the project reference table. Keep HTTP and EF Core dependencies out of Domain and Application. Infrastructure owns SQL Server and migrations.
- **AC3** — Start the API with controllers, injected handlers, Mapperly boundary mappings, FluentValidation, and field-level Problem Details.
- **AC4** — Connect Infrastructure to configured SQL Server. `GET /health/database` returns `200` with `databaseAvailable: true` when the database is reachable and `503` with Problem Details otherwise. Apply the shared persistence rules to persisted entities.
- **AC5** — Document local startup, SQL Server setup, and connection configuration. The reviewer requires no login or JWT.
- **AC6** — Start the API from the test project with an isolated SQL Server database.
- **AC7** — Run one SQL Server service in Compose with a named volume. Apply available migrations to `Inventory` and retain data across container replacement.
- **AC8** — Run the API on the host. The Compose setup uses the connection in `appsettings.Development.json` and starts without a `.env` file or user secrets. Support existing SQL Server through configuration. Reserve `web/` for Angular.
- **AC9** — Serve the OpenAPI document at `/openapi/v1.json` and Swagger UI at `/swagger/index.html` in Development. The Development IDE profile opens Swagger UI.

## Configuration and operational limits

The backend targets .NET 9. Compose binds the SQL Server port to `127.0.0.1:1433` and uses a named volume. The Angular workspace lives in `Inventory/web`. The local Angular dev server forwards its `/api` requests to the API on HTTPS port 5555.

## Exclusions and future work

Product, category, and gallery behavior and their migrations belong to API-01 through API-06. Angular screen implementation is outside this story.
