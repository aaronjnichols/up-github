# DataDashboard module

## What it does

-   Exposes a minimal-API surface for dashboards, charts, cards, metrics, and supporting reference data under the `/data-dashboards` root.
-   Persists data in the `DataDashboard` schema via `UnifiedPlatformDataContext` and respects `IsDeleted` soft-delete flags across all entities.
-   Stamps audit fields (`CreatedUtc`, `CreatedBy`, `ModifiedUtc`, `ModifiedBy`) with the current user (`ICurrentUserService`) and Unix time in milliseconds.
-   Adds the `ESG_DASHBOARD_ADMIN` claim when the caller belongs to the configured admin AD group so downstream policies can authorize elevated operations.

## Folder layout

-   [Module.cs](Module.cs): Registers scoped services, maps all endpoints, and wires claim enrichment.
-   Endpoints/: Thin HTTP layer for each resource; maps CRUD routes and query parameters.
-   Services/: Data-access layer using EF Core; enforces soft delete and ownership filters.
-   ViewModels/: DTOs exposed on the wire for each resource.

## Domain model at a glance

-   Categories → Metrics → DataPoints (optionally filtered by application code and date range).
-   UnitsOfMeasure and ValueTypes act as reference data for metrics and data points.
-   Dashboards contain Charts and Cards; both support per-item aggregation and optional date-range filters.
-   Charts also reference ChartTypes and ChartMetrics; Cards reference CardTypes and Metrics.

## Endpoints and usage

-   Base path: `/data-dashboards`
-   Common patterns: `GET /{resource}` (list), `GET /{resource}/{id}`, `POST /{resource}`, `PUT /{resource}/{id}`, `DELETE /{resource}/{id}` (soft delete).
-   Resource-specific behaviors:
    -   Categories, Metrics, Dashboards, CardAggregations: optional `applicationCode` query to scope results by app.
    -   DataPoints: optional `applicationCode`, `startDate`, and `endDate` query parameters; dates are inclusive and converted to UTC milliseconds.
    -   Charts/Cards: `/dashboard/{dashboardId}` routes for fetching items per dashboard.
    -   ChartMetrics: `/chart/{chartId}` route to fetch metrics for a chart.
    -   ChartAggregations and ChartDateRangeFilters: `/chart/{chartId}` routes return the per-chart configuration (singleton per chart).
    -   CardAggregations and CardDateRangeFilters: `/card/{cardId}` routes return the per-card configuration (singleton per card).

## Service conventions

-   All services live in Services/ and are registered as scoped in [Module.cs](Module.cs); interfaces mirror the concrete types for DI.
-   Queries always exclude `IsDeleted` records; deletes flip the flag instead of removing rows.
-   Creation/update pipelines populate audit fields with `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` and `ICurrentUserService.GetCurrentUser()` where required by the entity.
-   Relationships are eagerly loaded where needed for filtering (for example, aggregations filter by the dashboard application code via navigations).

## Working with the module

-   Adding a new resource follows the existing pattern: create a ViewModel, interface + service for persistence, an endpoints file to map CRUD routes, then register the service in [Module.cs](Module.cs).
-   Keep `RootPath` consistent when introducing new routes so they compose correctly with other modules.
-   When adding filters, prefer query parameters over request body fields and ensure EF includes the needed navigation properties before filtering.
-   Because soft delete is enforced in queries, be mindful of `FindAsync` usages that skip `IsDeleted` filtering and adjust when needed.

## Testing and validation

-   Use `dotnet test UnifiedPlatform.Test/UnifiedPlatform.Test.csproj` from the repository root to run the suite; add focused tests alongside new behaviors.
-   Favor integration-style tests for endpoint wiring and service-level unit tests for validation and filtering logic.
