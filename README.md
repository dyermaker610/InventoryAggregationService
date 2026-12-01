# Inventory Aggregation Service

A .NET 10 HTTP service that retrieves the complete inventory dataset, excludes zero-quantity records, and returns inventory totals grouped by category.

## Configure and run

The API key is required and must be supplied outside source control. In PowerShell:

```powershell
$env:InventoryApi__ApiKey = "<api-key>"
dotnet run --project InventoryAggregationService.Api -- --urls http://localhost:5000
```

The base URL defaults to `https://stg.prologmobile.com/`. The service sends the key in the `X-API-Key` header.

Call `GET http://localhost:5000/api/inventory/categories` to retrieve the aggregate. Upstream failures or invalid/incomplete pagination return HTTP 502 with a Problem Details response.

In the Development environment, open `http://localhost:5000/scalar/v1` to browse the API and send requests. The OpenAPI document is available at `http://localhost:5000/openapi/v1.json`. Configure the API key before starting the service; Scalar's request runner calls the same API endpoint.

Run the unit tests with:

```powershell
dotnet test InventoryAggregationService.slnx
```

## Architecture

The API endpoint calls `IInventoryApiClient` to retrieve all pages, then passes the resulting records to `IInventoryAggregator`. The API client owns HTTP, API-key configuration, pagination, and response consistency checks. The aggregator contains only transformation logic, so it can be tested without HTTP. The endpoint converts known upstream failures into a 502 response instead of exposing an unhandled exception.

The solution uses dependency injection and `IHttpClientFactory`. xUnit and `Microsoft.NET.Test.Sdk` are used for tests. No persistence or resilience package is used.

## Assumptions and limitations

- The API key is provided as `InventoryApi__ApiKey`; it is not stored in the repository. The upstream header is `X-API-Key`.
- Each request fetches all pages with the maximum page size of 25. This favors a straightforward, fresh result over caching or request efficiency.
- Category names are trimmed and grouped case-insensitively. The first trimmed spelling encountered is returned. Categories are sorted alphabetically; items are sorted by ID.
- A tie for most recently updated is resolved by choosing the record with the lowest ID.
- The client rejects inconsistent page metadata, repeated record IDs, and a final record count that does not match the upstream total. It does not retry failures; callers can retry the endpoint.
- There is no cache, database, authentication on the service's own endpoint, or advanced logging.

### What I would do with more time

In rough priority order:

1. Retries and backoff. Add bounded retries with jittered exponential backoff for transient upstream failures (5xx, 408, 429 with `Retry-After`, timeouts, transport errors), with a per-attempt and a total timeout. `Microsoft.Extensions.Http.Resilience` would provide this functionality.
2. Specific exception type. Replace the bare `Exception` thrown by the client with an `InventoryApiException`, and have the endpoint catch only that. A client disconnect would then no longer be reported as an upstream 502.
3. Stricter record validation. Treat missing `price`, `quantity` or `lastUpdated` as errors instead of defaulting them to `0` or `DateTimeOffset.MinValue`. Decide explicitly how to handle negative price or quantity and blank categories. Today a negative quantity counts as available stock.
4. More unit tests.
   - Client resilience: timeout, 400 and 429, malformed JSON, duplicate IDs, page metadata mismatch, and retry-then-succeed.
   - Aggregator: several categories and ordering, empty input, and a category that contains only zero-quantity records.
7. Performance and operations. Cache the aggregate, since the dataset is static. Fetch pages 2..N in parallel with a concurrency limit. Add a health endpoint, correlation IDs in logs, and rate limiting on the service's own endpoint.
