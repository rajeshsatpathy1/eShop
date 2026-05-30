# EF Core Anti-Patterns Training Plan

## Overview

A dedicated training feature built into this eShop project to demonstrate 8 common EF Core
anti-patterns side-by-side with their correct implementations. Each anti-pattern lives on its
own interactive WebApp page, backed by purpose-built demo endpoints in a new `Training.API`
microservice. The code never touches production business logic.

---

## Architecture Decisions

### 1 — New Project: `Training.API`

| Property | Value |
|---|---|
| Location | `src/Training.API/` |
| Type | ASP.NET Core Minimal API |
| Framework | net10.0 |
| Database | Shares `catalogdb` and `orderdb` (read-only for most demos) |
| Infrastructure | References `Ordering.Infrastructure` (gets `OrderingContext`) and `Catalog.API` (gets `CatalogContext`) |
| AppHost registration | `WithReference(catalogDb)` + `WithReference(orderDb)` |

> **Why a new project and not add endpoints to the existing APIs?**  
> Keeps training/demo code completely isolated from production code. We can delete or ignore
> this project entirely in a real deployment without touching anything else.

---

### 2 — Render Mode for Training Pages

#### Current pattern in WebApp: `@attribute [StreamRendering]`

- The server renders the component once, streams the HTML to the browser, and the connection
  closes immediately.
- Blazor leaves no persistent circuit on the server after the initial render.
- Button clicks and interactive state changes require a full round-trip (form POST or full
  navigation). There is no way to update a part of the page in-place without a page reload.
- **Best for**: read-only display pages (catalog grid, order history) where SEO and fast TTFB
  matter more than interactivity.

#### Recommended pattern for training pages: `@rendermode InteractiveServer`

- Establishes a SignalR WebSocket connection between the browser and server after the initial
  render.
- `EventCallback` handlers on buttons fire on the server without any page reload.
- Component state (`bool isRunning`, `string? result`, `long elapsedMs`) is kept in memory on
  the server and pushed to the browser instantly.
- Timers (`System.Threading.Timer`) work naturally inside the component lifecycle, which is
  what powers the auto-dismiss notification.
- **Trade-off**: each open browser tab holds one server-side circuit (SignalR connection + Blazor
  state). For a training/internal tool this is completely fine.
- **Verdict**: use `@rendermode InteractiveServer` on every training page.

---

### 3 — Notification System

A shared component `TimedAlert.razor` (placed in `Components/Training/`) is used on every
demo page to surface results.

- Displays a Bootstrap `alert` banner beneath the button row.
- Color-coded: **`alert-warning`** for the anti-pattern run, **`alert-success`** for the fix run.
- Shows: elapsed milliseconds, row count returned, and a one-line interpretation.
- Auto-dismisses after **5 seconds** via `System.Threading.Timer` + `InvokeAsync(StateHasChanged)`.
- Can also be manually dismissed with the standard Bootstrap × button.

---

## File Layout

```
src/
  Training.API/
    Training.API.csproj
    Program.cs
    GlobalUsings.cs
    Demos/
      NplusOne/           AP-1
      CartesianExplosion/ AP-2
      ClientSideEval/     AP-3
      Overfetching/       AP-4
      Pagination/         AP-5
      SyncQueries/        AP-6
      AsNoTracking/       AP-7
      MissingIndex/       AP-8

src/WebApp/
  Components/
    Training/
      TimedAlert.razor           (shared notification component)
    Pages/
      Training/
        Index.razor              (hub / overview page)
        NplusOne.razor           AP-1
        CartesianExplosion.razor AP-2
        ClientSideEval.razor     AP-3
        Overfetching.razor       AP-4
        Pagination.razor         AP-5
        SyncQueries.razor        AP-6
        AsNoTracking.razor       AP-7
        MissingIndex.razor       AP-8
```

Also required:

- `src/eShop.AppHost/Program.cs` — register `Training.API` with `catalogDb` + `orderDb`
- `src/WebApp/Extensions/Extensions.cs` — register `TrainingService` (typed HttpClient)
- `Directory.Packages.props` — no new package versions needed; project reuses existing ones

---

## Anti-Pattern Catalog

### Status Legend

- `[ ]` Not Started  
- `[~]` In Progress  
- `[x]` Complete  

---

### AP-1 — N+1 Query Problem `[ ]`

**The concept**  
Loading a list, then looping over it and hitting the database once per row to load related
data — one query for orders, then N queries for each order's items.

**Domain**  
`Order` → `OrderItems` (Ordering context)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/n-plus-one/bad` | Loads orders then loops in C# with a separate `.Where()` per order |
| `GET /training/n-plus-one/fixed` | Single query using `.Include(o => o.OrderItems)` |

**What both endpoints return**  
`{ queryCount, rowsReturned, elapsedMs, orders: [...] }`  
The `queryCount` field is driven by a lightweight EF Core `DiagnosticListener` interceptor that
counts `CommandExecuted` events per request.

**WebApp page** (`/training/n-plus-one`)  
- Two buttons: **Run Anti-Pattern** / **Run Fix**
- `TimedAlert` showing elapsed time + DB query count
- Collapsible code panels showing the bad vs fixed LINQ side-by-side

---

### AP-2 — Cartesian Explosion (Overusing Includes) `[ ]`

**The concept**  
Using multiple `.Include()` calls for separate one-to-many collections on the same root entity
triggers a cross-join in the database, multiplying rows exponentially.

**Domain**  
`Order` → `OrderItems` + `Order` → `Buyer` → `PaymentMethods` (Ordering context)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/cartesian/bad` | `Include(o => o.OrderItems).Include(o => o.Buyer.PaymentMethods)` |
| `GET /training/cartesian/fixed` | Same query with `.AsSplitQuery()` appended |

**What both endpoints return**  
`{ rawRowsFromDb, distinctOrdersReturned, elapsedMs }`  
Row count from a companion raw-SQL query illustrates the explosion.

**WebApp page** (`/training/cartesian-explosion`)  
- Buttons + `TimedAlert`
- Bar showing raw DB rows vs distinct orders — the visual gap is the explosion

---

### AP-3 — Client-Side Evaluation in Filter Clauses `[ ]`

**The concept**  
Putting an untranslatable C# expression inside `.Where()` forces EF Core (< v3) to download
the whole table; EF Core 3+ throws at runtime instead. Correct approach: only use translatable
expressions in `.Where()`; apply C# logic at the end in `.Select()`.

**Domain**  
`CatalogItem` (Catalog context, ~500 rows with seeded data)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/client-eval/bad` | Calls a custom C# helper inside `.Where()` — throws `InvalidOperationException` in EF Core 3+ |
| `GET /training/client-eval/fixed` | Moves the same logic to a translatable SQL predicate inside `.Where()`, or shifts it to the final `.Select()` projection |

**What both endpoints return**  
Bad endpoint returns `{ error, message }`. Fixed endpoint returns `{ rowsReturned, elapsedMs }`.

**WebApp page** (`/training/client-side-eval`)  
- Running the bad version shows the exception message in a red `TimedAlert`
- Running the fix shows success with timing in a green alert
- Explains the "safe zone" rule: `Where` must be translatable; `Select` is client-side safe

---

### AP-4 — Overfetching Columns (Lack of Projection) `[ ]`

**The concept**  
Fetching full entities (`SELECT *`) when only 2–3 columns are needed wastes bandwidth and
memory. `CatalogItem` has a `vector(384)` embedding column — a 1500-byte payload per row.

**Domain**  
`CatalogItem` (Catalog context)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/overfetch/bad` | `context.CatalogItems.ToListAsync()` — returns full entities including `Embedding` |
| `GET /training/overfetch/fixed` | `.Select(ci => new { ci.Id, ci.Name, ci.Price })` — projects only what the UI needs |

**What both endpoints return**  
`{ rowsReturned, payloadBytes, elapsedMs }`  
Payload size is measured server-side via `JsonSerializer.SerializeToUtf8Bytes()`.

**WebApp page** (`/training/overfetching`)  
- Side-by-side payload size numbers make the difference tangible
- Notes the tracking exception: full entity is needed if you intend to call `SaveChanges`

---

### AP-5 — Missing Pagination (Fetching Every Row) `[ ]`

**The concept**  
Pulling an unbounded result set destroys memory and performance at scale. Traditional
`.Skip(n).Take(pageSize)` (offset pagination) degrades as `n` grows because the DB must scan
all skipped rows. Keyset pagination avoids this by filtering on the last seen ID.

**Domain**  
`CatalogItem` (Catalog context — seeded with enough rows to show difference)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/pagination/bad` | `context.CatalogItems.ToListAsync()` — no limit |
| `GET /training/pagination/offset?page=N&size=20` | `.Skip((page-1)*size).Take(size)` — traditional offset |
| `GET /training/pagination/keyset?afterId=N&size=20` | `.Where(ci => ci.Id > afterId).Take(size)` — keyset / cursor |

**What all three return**  
`{ rowsReturned, elapsedMs, explanation }`

**WebApp page** (`/training/pagination`)  
- Three buttons, each populates its own `TimedAlert`
- Explanation of why keyset wins at high page numbers

---

### AP-6 — Synchronous Database Queries `[ ]`

**The concept**  
Calling `.ToList()` (sync) or blocking with `.Result` ties up an ASP.NET Core thread-pool
thread for the entire duration of the DB round-trip, starving the server under load.

**Domain**  
`CatalogItem` (Catalog context)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/sync/bad` | `context.CatalogItems.ToList()` — synchronous block |
| `GET /training/sync/fixed` | `await context.CatalogItems.ToListAsync()` |

**What both endpoints return**  
`{ rowsReturned, elapsedMs, threadId }` — thread IDs illustrate thread reuse (or lack of it).

**WebApp page** (`/training/sync-queries`)  
- Conceptual diagram showing the blocked thread vs freed thread with await

---

### AP-7 — Applying AsNoTracking on Data Mutations `[ ]`

**The concept**  
`.AsNoTracking()` skips change-tracking snapshots, which is a great read performance win.
But if you load an entity with `AsNoTracking` and then call `SaveChanges`, EF Core never sees
your modifications. The fix for high-performance bulk updates is `ExecuteUpdateAsync`.

**Domain**  
`CatalogItem` (Catalog context — updates `Price`)

**Training.API endpoints**

| Route | Description |
|---|---|
| `POST /training/no-tracking/bad` | Loads item with `.AsNoTracking()`, mutates, calls `SaveChanges` — no-op |
| `POST /training/no-tracking/fixed-tracking` | Loads item normally (with tracking), mutates, calls `SaveChanges` — works |
| `POST /training/no-tracking/fixed-bulk` | `ExecuteUpdateAsync(s => s.SetProperty(...))` — no load needed |

**What the endpoints return**  
`{ rowsAffected, elapsedMs, explanation }`

**WebApp page** (`/training/as-no-tracking`)  
- Demonstrates the silent failure clearly — the "bad" route returns 0 rows affected
- Shows the two correct strategies and when to prefer each

---

### AP-8 — Missing Index Coverage `[ ]`

**The concept**  
A beautifully written LINQ query can still cause a full table scan if the queried column has
no index. Missing indexes waste 80–90% of query efficiency.

**Domain**  
`CatalogItem` (Catalog context — filter on `Price`, which has no index by default)

**Training.API endpoints**

| Route | Description |
|---|---|
| `GET /training/index/bad` | `.Where(ci => ci.Price < threshold)` — full scan, no index on `Price` |
| `GET /training/index/fixed` | Same query but `CatalogContext` has `HasIndex(ci => ci.Price)` added |

The "fixed" endpoint uses a second `DbContext` subclass (`CatalogContextWithPriceIndex`) that
adds the extra index, registered separately, so both paths can be compared in the same running
app without a migration that would affect production data.

**What both endpoints return**  
`{ rowsReturned, elapsedMs, executionPlan }` — includes the raw `EXPLAIN ANALYZE` output from
Postgres so the scan type (Seq Scan vs Index Scan) is visible.

**WebApp page** (`/training/missing-index`)  
- Shows execution plan diff (Seq Scan → Index Scan)
- Notes the write trade-off: every extra index is updated on every `INSERT`/`UPDATE`/`DELETE`

---

## Implementation Order

| # | Anti-Pattern | Status |
|---|---|---|
| 1 | Project scaffold (Training.API + AppHost wiring + WebApp service + shared TimedAlert) | `[x]` |
| 2 | AP-1 N+1 | `[ ]` |
| 3 | AP-2 Cartesian Explosion | `[ ]` |
| 4 | AP-3 Client-Side Eval | `[ ]` |
| 5 | AP-4 Overfetching | `[ ]` |
| 6 | AP-5 Pagination | `[ ]` |
| 7 | AP-6 Sync Queries | `[ ]` |
| 8 | AP-7 AsNoTracking on Mutations | `[ ]` |
| 9 | AP-8 Missing Index | `[ ]` |

---

## Open Questions / Notes

- **Seeding**: Training.API can rely on the existing `CatalogContextSeed` and
  `OrderingContextSeed` that run at app startup. No extra seed data needed initially; if row
  counts are too small to show meaningful timing differences, a small dedicated seed can be
  added inside Training.API's `Program.cs`.
- **Query count interceptor** (needed for AP-1 and AP-2): a scoped `ISaveChangesInterceptor` /
  `IDbCommandInterceptor` stored in a `QueryCounterService` (scoped DI) that each request resets
  and reads.
- **Auth**: Training.API endpoints are anonymous — no auth middleware for simplicity.
- **Navigation**: A "Training" link will be added to the WebApp `HeaderBar` or as a discreet
  footer link so it doesn't disrupt the store UI.
