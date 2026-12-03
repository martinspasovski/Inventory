# FE-00 Set up the frontend workspace

## User story and dependencies

As a developer, I want a local Angular workspace connected to the Inventory API so I can deliver features with a consistent folder and routing structure.

**Prerequisite** [API-00](../api/API-00-create-solution.md).

## Design rationale

Group routes, screens, and HTTP clients by feature. Keep API configuration and common error handling in one place so feature clients can focus on their own contracts.

## Functional data flow

Browser route → feature screen → feature HTTP client → Inventory API.

## Acceptance criteria

- **AC1** — The Angular app builds and runs from `Inventory/web`. The README provides the commands to start it and connect it to the local API.
- **AC2** — The application opens on the inventory overview and uses an English workspace shell with navigation to inventory and categories as those screens become available.
- **AC3** — Place product and gallery clients in `features/products/data-access` and the category client in `features/categories/data-access`. Keep shared HTTP configuration and Problem Details parsing in `core/http`.
- **AC4** — Common error handling lets forms display field errors inline and lets features report action outcomes via accessible notifications. The workspace can be opened without signing in.
- **AC5** — Check `/api/health/database` at startup without blocking navigation. Show an API-unavailable banner for a non-200 response, failure, or five-second timeout. **Check again** repeats the check and clears the banner on success.
