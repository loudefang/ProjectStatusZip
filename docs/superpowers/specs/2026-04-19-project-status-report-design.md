# Project Status Report — Design Spec

**Date:** 2026-04-19
**Author:** Louis Lou (with Claude)
**Status:** Draft — pending approval

## 1. Goal

Deliver a working *Project Status Report* web application that supports **browse, search, add, modify, and delete** operations on weekly status reports, built on the classic three-tier architecture:

- **Presentation** — ASP.NET Core (.NET 10) Web API + the rewired `standalone.html` served as a static file.
- **Business** — service layer with DTOs, validation, mapping, and status-transition rules.
- **Data** — EF Core (SQLite provider) with repositories + Code-First migrations.

The existing `Project Status Report _standalone_.html` (a bundled React prototype) is the source of truth for the UI. Its code has been extracted, gutted of its in-memory data, and rewired to call the new API.

## 2. Scope

### In scope
- Full browse/search/add/edit/delete of reports.
- Persistence of the **complete editor state** per report — General, Project Overview, Current Sprint, Epics, PBIs, Sprint Timesheet, and Weekly PBI groups (user-chosen scope, Option A).
- Server-side filtering on the advanced-search fields (area, manager, week, status, reviewer) plus basic pagination.
- Batch delete of selected rows from the toolbar.
- Status transitions: `Draft → Pending Team Member Submission → Pending Project Manager Review → Approved`, with "reopen to Draft" allowed.
- SQLite file database, seeded on first run with the 12 sample reports and the default editor payload.

### Out of scope
- Authentication, authorization, multi-user concurrency.
- Soft-delete, audit history, versioning.
- Real-time collaboration, attachments, comments.
- UI/E2E automated tests (manual test checklist only).
- Deployment / containerization beyond `dotnet run` on localhost.

## 3. Architecture

```
+-----------------------+          +-----------------------+          +-----------------------+
|  ProjectStatus.Web    | -------> | ProjectStatus.Business| -------> |   ProjectStatus.Data  |
|  Controllers          |          |  Services, DTOs,      |          |  EF Core DbContext,   |
|  Static files (HTML)  |          |  Validation, Mapping  |          |  Repositories, Seed   |
+-----------------------+          +-----------------------+          +-----------------------+
             |                                                                    |
             v                                                                    v
     http://localhost:5000                                              projectstatus.db (SQLite)
```

- Strict dependency direction: **Web → Business → Data**. Web must not reference Data.
- Entities live in Data; DTOs live in Business; Web speaks only DTOs.
- One ASP.NET Core process serves both API (`/api/*`) and frontend (`/` → `wwwroot/index.html`). Same-origin, no CORS.

### Solution layout

```
ProjectStatusZip/
├── Project Status Report _standalone_.html   # original prototype (reference only)
├── ProjectStatus.sln
├── README.md
├── docs/superpowers/specs/2026-04-19-project-status-report-design.md
├── src/
│   ├── ProjectStatus.Web/
│   │   ├── Controllers/ReportsController.cs
│   │   ├── Controllers/OptionsController.cs
│   │   ├── Middleware/ExceptionMiddleware.cs
│   │   ├── wwwroot/index.html
│   │   ├── Program.cs
│   │   └── appsettings.json
│   ├── ProjectStatus.Business/
│   │   ├── Services/IReportService.cs
│   │   ├── Services/ReportService.cs
│   │   ├── Services/IOptionsService.cs
│   │   ├── Services/OptionsService.cs
│   │   ├── Dtos/*.cs
│   │   ├── Mapping/ReportMapper.cs
│   │   └── Validation/*.cs
│   └── ProjectStatus.Data/
│       ├── Entities/*.cs
│       ├── AppDbContext.cs
│       ├── Repositories/IReportRepository.cs
│       ├── Repositories/ReportRepository.cs
│       ├── Migrations/
│       └── Seed/SeedData.cs
└── tests/
    └── ProjectStatus.Tests/
        ├── Services/ReportServiceTests.cs
        └── Api/ReportsControllerTests.cs
```

## 4. Data model

### `Reports` (one row per report)

| Column              | Type               | Notes                                                         |
|---------------------|--------------------|---------------------------------------------------------------|
| `Id`                | INTEGER PK         | auto-increment                                                |
| `Code`              | TEXT UNIQUE        | e.g. `RPT-2088`; assigned at insert time                      |
| `Project`           | TEXT               | list-view column                                              |
| `Name`              | TEXT (≤ 200)       | list-view column                                              |
| `Week`              | TEXT               | list-view column, e.g. `2026 W16 (04/12/2026 - 04/18/2026)`   |
| `Manager`           | TEXT               | list-view column                                              |
| `Status`            | TEXT               | `Draft`, `PendingTeamMember`, `PendingPmReview`, `Approved`   |
| `CreatedAt`         | TEXT (ISO-8601)    | UTC                                                           |
| `UpdatedAt`         | TEXT (ISO-8601)    | UTC                                                           |
| **General**         |                    | all simple scalar fields embedded                             |
| `ProjectName`       | TEXT               |                                                               |
| `ProjectManager`    | TEXT               |                                                               |
| `ProjectStart`      | TEXT               | kept as text to preserve display format                       |
| `ProjectEnd`        | TEXT               |                                                               |
| `ReportYear`        | TEXT               |                                                               |
| `ReportWeek`        | TEXT               |                                                               |
| `WeekStart`         | TEXT               |                                                               |
| `WeekEnd`           | TEXT               |                                                               |
| `ClientName`        | TEXT               |                                                               |
| `Summary`           | TEXT               | HTML (rich-text)                                              |
| **Overview**        |                    |                                                               |
| `OverviewStatus`    | TEXT               | `Active`, `On Hold`, `At Risk`, `Closed`                      |
| `ApprovedBudget`    | REAL               |                                                               |
| `CurrentBudget`     | REAL               |                                                               |
| `TotalHours`        | REAL               | computed server-side from `TimesheetEntries.Hours` sum        |
| `OverrunHours`      | REAL               |                                                               |
| `ProgressPercent`   | INTEGER            | 0–100                                                         |
| **Sprint**          |                    |                                                               |
| `SprintStatus`      | TEXT               | `Not Started`, `In Progress`, `In Review`, `Completed`        |
| `SprintProgress`    | TEXT               | e.g. `82%`                                                    |
| `SprintCapacity`    | REAL               |                                                               |
| `SprintEstimate`    | REAL               |                                                               |
| `SprintActual`      | REAL               |                                                               |
| `SprintStart`       | TEXT               |                                                               |
| `SprintEnd`         | TEXT               |                                                               |

### Child tables

All children carry `ReportId` (FK, cascade delete) and `SortOrder` (INTEGER).

- `Epics(Id PK, ReportId, SortOrder, EpicId, Title, Status, Effort, Actual, Remaining)`
- `Pbis(Id PK, ReportId, SortOrder, PbiId, Name, Status, Est, Actual, Remaining)`
- `TimesheetEntries(Id PK, ReportId, SortOrder, Task, Resource, Hours, Description)`
- `WeeklyGroups(Id PK, ReportId, SortOrder, Title, IsOpen, Total)` — `Total` is persisted but recomputed from items on save.
- `WeeklyItems(Id PK, GroupId, SortOrder, Name, Hours)`

### `Code` generation

On create, `ReportService` reads the max numeric suffix of existing `Code` values and issues `"RPT-" + (max + 1)`. Seed data uses `RPT-2076` through `RPT-2087`, so the first user-created report is `RPT-2088`, matching the prototype. If no rows exist, the first code is `RPT-2088`. The read-then-insert is executed inside a single EF transaction to prevent duplicates under sequential creates.

### Defaults for a newly-created report

Only the three fields from the New Report modal are supplied by the client (`project`, `name`, `week`). The server sets the rest:

- `Code` — generated as above.
- `Manager` — defaulted to the constant `"Louis Lou"` (placeholder single-user value; lifted to config later when auth lands).
- `Status` — `Draft`.
- `CreatedAt` / `UpdatedAt` — `DateTime.UtcNow`.
- `General.ProjectName` — copied from `project` input.
- All other General / Overview / Sprint scalars default to empty string or `0`.
- `Epics`, `Pbis`, `TimesheetEntries`, `WeeklyGroups` — empty (no default payload copied). The editor will show empty tables for a fresh report; seed-data defaults only apply to the 12 sample rows created at first startup.
- `template` on the input DTO is accepted but currently ignored (reserved for future template-library feature).

### Concurrency

Single-user local app. No row-versioning. Last-write-wins on `PUT`.

## 5. REST API

Base path `/api`. All payloads JSON. No auth.

| Method | Path                                 | Purpose                          | Body / Query                                                                                  |
|--------|--------------------------------------|----------------------------------|-----------------------------------------------------------------------------------------------|
| GET    | `/api/reports`                       | List for Browse view             | query: `q, area, manager, week, status, reviewer, page, pageSize` → `{ items, total, page, pageSize }` |
| GET    | `/api/reports/{code}`                | Full report for Editor           | —                                                                                             |
| POST   | `/api/reports`                       | Create from "New Report" modal   | `{ project, name, week, template? }`                                                          |
| PUT    | `/api/reports/{code}`                | Full update (Save Draft)         | full `ReportDto`; children fully replaced                                                     |
| PATCH  | `/api/reports/{code}/status`         | Status transition only           | `{ status: "PendingPmReview" }`                                                               |
| DELETE | `/api/reports/{code}`                | Single delete                    | —                                                                                             |
| DELETE | `/api/reports`                       | Batch delete                     | `{ codes: ["RPT-2087", ...] }`                                                                |
| GET    | `/api/options`                       | Dropdown enums                   | → `{ projects[], weeks[], managers[], reviewers[], areas[], statuses[] }`                     |

### Conventions
- `200` success, `201` on create (with `Location` header), `204` on delete, `400` validation (`{ errors: [{ field, message }] }`), `404` not-found.
- `PUT` and `POST` return the full updated DTO.
- `PUT` is transactional: child tables are replaced in one EF transaction.
- Derived numbers (`TotalHours`, `WeeklyGroup.Total`) are recomputed server-side before persisting.

## 6. Business layer

### `IReportService`

```csharp
Task<PagedResult<ReportListItemDto>> QueryAsync(ReportQuery query, CancellationToken ct);
Task<ReportDto?>                     GetByCodeAsync(string code, CancellationToken ct);
Task<ReportDto>                      CreateAsync(CreateReportDto input, CancellationToken ct);
Task<ReportDto>                      UpdateAsync(string code, ReportDto input, CancellationToken ct);
Task<ReportDto>                      ChangeStatusAsync(string code, ReportStatus status, CancellationToken ct);
Task                                 DeleteAsync(string code, CancellationToken ct);
Task                                 DeleteManyAsync(IEnumerable<string> codes, CancellationToken ct);
```

### Layer responsibilities
- **Controller** — model-binding, HTTP status mapping. No business logic.
- **Service** — orchestration, validation invocation, code generation, derived-total computation, status-transition rules, mapping via `ReportMapper`.
- **Repository** — pure EF Core data access: `IQueryable` composition for filters, `Include` for children, `SaveChanges`.

### Validation (FluentValidation)
- **Create**: `Project` required, `Name` required and ≤ 200, `Week` required.
- **Update**: Create rules + numeric fields ≥ 0; `ProgressPercent` 0–100; date-like strings parseable where strict.
- **Status transitions**: allowed moves are `Draft → PendingTeamMember → PendingPmReview → Approved`, plus `* → Draft` ("reopen"). Any other transition returns `400`.

### Mapping
Hand-written `ReportMapper` (~80 LOC). No AutoMapper.

### DI registration (Program.cs)

```csharp
services.AddDbContext<AppDbContext>(o => o.UseSqlite(cfg.GetConnectionString("Default")));
services.AddScoped<IReportRepository, ReportRepository>();
services.AddScoped<IReportService, ReportService>();
services.AddScoped<IOptionsService, OptionsService>();
services.AddValidatorsFromAssemblyContaining<ReportValidator>();
```

## 7. Frontend rewire

The original `Project Status Report _standalone_.html` stays in the repo **unmodified** as visual reference. A new `src/ProjectStatus.Web/wwwroot/index.html` is assembled from the extracted pieces under `_unpacked/`:

1. Reuse the `_template.html` HTML shell + full CSS block verbatim.
2. Load React 18 + Babel-standalone from CDN.
3. Inline the six app scripts in the original load order:
   `icons → sampledata(gutted) → Browse → NewReportModal → Editor → App`.

### Rewire diffs

| File                 | Change                                                                                                                                                                                                         |
|----------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `sampledata.js`      | Delete `SAMPLE_REPORTS` and `DEFAULT_REPORT_DATA`. Replace `PROJECT_OPTIONS` / `WEEK_OPTIONS` with empty arrays that the app fills from `GET /api/options` on mount.                                           |
| `app.js`             | On mount, `fetch('/api/reports')` → `setReports`. `createReport` calls `POST /api/reports`. Add `deleteReport(code)` / `deleteMany(codes)` helpers. Keep `localStorage` view-restore.                          |
| `Browse.js`          | Toolbar **Delete** → `DELETE /api/reports` with selected codes, then refresh list. Advanced-search panel debounces (300 ms) and calls `GET /api/reports?...`. Per-column filters stay client-side for now.    |
| `Editor.js`          | On mount, `fetch('/api/reports/{code}')` → hydrate `data`. **Save Draft** → `PUT /api/reports/{code}`. **Submit for Review** → `PUT` then `PATCH .../status`. **Cancel** discards local state and navigates back. |
| `NewReportModal.js`  | Consumes options from state (populated from `/api/options`). No client-side id generation.                                                                                                                     |

### Shared helper

```js
const api = {
  get:  (p)     => fetch(p).then(r => r.ok ? r.json() : Promise.reject(r)),
  send: (m,p,b) => fetch(p,{method:m, headers:{'Content-Type':'application/json'}, body: b && JSON.stringify(b)}).then(r => r.ok ? (r.status===204?null:r.json()) : Promise.reject(r)),
};
```

### Error surfacing

A tiny `showError(msg)` utility renders a 3-second top-right toast. No notification libraries.

## 8. Cross-cutting

### Error handling
- Global `ExceptionMiddleware` → `500 { error, traceId }` for unhandled exceptions.
- Validation failures → `400 { errors: [{ field, message }] }`.
- `NotFound` → `404 { error: "..." }`.

### Logging
- Default `ILogger<T>` to console.
- One info log per write operation: `created RPT-2089`, `updated RPT-2089`, `status RPT-2089 → PendingPmReview`, `deleted RPT-2089`, `batch-deleted N reports`.

### Startup
`Program.cs`:
1. Register services + DbContext.
2. `db.Database.Migrate()`.
3. `SeedData.EnsureSeeded(db)` — if `Reports` is empty, insert 12 sample rows; attach the full `DEFAULT_REPORT_DATA` payload to the first one.
4. `UseExceptionHandler` / middleware.
5. `UseDefaultFiles()` + `UseStaticFiles()` so `/` serves `wwwroot/index.html`.
6. `MapControllers()`.

### Configuration (`appsettings.json`)

```json
{
  "ConnectionStrings": { "Default": "Data Source=projectstatus.db" },
  "Logging": { "LogLevel": { "Default": "Information" } },
  "Kestrel": { "Endpoints": { "Http": { "Url": "http://localhost:5000" } } }
}
```

### Testing (`ProjectStatus.Tests`, xUnit)

- **Service tests** against in-memory SQLite (`Data Source=:memory:` held open for connection lifetime):
  - create assigns next `RPT-xxxx` code and seeds default editor payload;
  - update replaces children transactionally;
  - status transitions honor the allowed graph;
  - batch delete removes all specified rows, missing codes ignored;
  - validation errors surface with field names.
- **API integration tests** via `WebApplicationFactory<Program>`:
  - happy-path round-trip for each endpoint;
  - 404 on unknown code;
  - 400 on invalid payload (missing `Project`, bad status transition).
- No UI/E2E tests in this pass.

### Manual test checklist (documented in README)
1. `dotnet run --project src/ProjectStatus.Web` → open `http://localhost:5000`.
2. Browse page shows 12 seed rows.
3. Advanced-search filters narrow results.
4. Per-column filter inputs narrow results (client-side).
5. New Report → modal → Create → opens editor with default payload.
6. Edit any field, Save Draft → reopen → field persisted.
7. Submit for Review → list shows `Pending Project Manager Review`.
8. Select several rows → Delete → rows removed.
9. Refresh browser → list state comes from SQLite (no localStorage dependency).

### README
At repo root. Contents: prerequisites (.NET 10 SDK), run command, architecture sketch (ASCII), API table, manual test checklist, known limitations.

## 9. Risks & mitigations

| Risk                                                                                  | Mitigation                                                                           |
|---------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------|
| Re-assembled frontend drifts visually from original prototype                         | Reuse `_template.html` CSS verbatim; script load order mirrors original              |
| `PUT` "full replace" of children loses rows if payload is wrong                       | Wrap in transaction; integration test asserts round-trip fidelity                    |
| `.NET 10` SDK unavailable on target machine                                           | README prerequisite; `global.json` pins SDK band                                     |
| SQLite file locked by stale process                                                   | Single-process local app; `using` of `DbContext` enforces connection disposal        |
| Babel-standalone CDN blocked offline                                                  | README documents; optional next step is to precompile JSX (out of scope here)        |

## 10. Open decisions (none)

All open questions from brainstorming have been resolved. Ready to proceed to implementation plan.
